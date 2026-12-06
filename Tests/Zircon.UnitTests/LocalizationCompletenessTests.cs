using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using Client.Envir;
using Client.Envir.Translations;
using Client.Extensions;
using Client.Scenes.Views;
using Client.UserModels;
using Library;
using Library.MirDB;
using Library.Persistence;
using Library.SystemModels;
using MirDB;
using Shared.Rendering.UI;
using Xunit;
using ClientChineseMessages = Client.Envir.Translations.ChineseMessages;
using ClientEnglishMessages = Client.Envir.Translations.EnglishMessages;
using ClientStringMessages = Client.Envir.Translations.StringMessages;
using ServerChineseMessages = Server.Envir.Translations.ChineseMessages;
using ServerEnglishMessages = Server.Envir.Translations.EnglishMessages;
using ServerStringMessages = Server.Envir.StringMessages;
using UiFont = Shared.Rendering.UI.Font;
using UiFontStyle = Shared.Rendering.UI.FontStyle;
using UiTextFormatFlags = Shared.Rendering.UI.TextFormatFlags;

namespace Zircon.UnitTests
{
    [Collection("UiHost")]
    public sealed class LocalizationCompletenessTests
    {
        private static readonly Regex CjkRegex = new(@"[\u4e00-\u9fff]", RegexOptions.Compiled);
        private static readonly Regex PlaceholderRegex = new(@"\{(\d+)(?::[^}]*)?\}", RegexOptions.Compiled);
        private static readonly Regex UnmatchedButtonOpenRegex = new(@"\[[^\[\]:\r\n]+:[^\[\]\r\n]+\]", RegexOptions.Compiled);

        private static string FindRepoRoot()
        {
            string dir = AppContext.BaseDirectory;
            for (int i = 0; i < 8 && dir != null; i++)
            {
                if (File.Exists(Path.Combine(dir, "Zircon Server.sln")))
                    return dir;
                dir = Directory.GetParent(dir)?.FullName;
            }

            throw new DirectoryNotFoundException("Could not locate Zircon Server.sln from test base directory.");
        }

        private static bool ContainsCjk(string value) =>
            !string.IsNullOrEmpty(value) && CjkRegex.IsMatch(value);

        private static HashSet<string> ExtractPlaceholderIndices(string value)
        {
            HashSet<string> indices = new(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(value))
                return indices;

            foreach (Match match in PlaceholderRegex.Matches(value))
                indices.Add(match.Groups[1].Value);

            return indices;
        }

        private sealed class EmptySystemBackend : ISessionStorageBackend
        {
            public bool SupportsIncrementalDeltas => false;
            public void Initialize(Session session, IReadOnlyDictionary<Type, ADBCollection> collections) { }
            public bool LoadSystem(Session session, IReadOnlyDictionary<Type, ADBCollection> collections) => false;
            public void LoadUsers(Session session, IReadOnlyDictionary<Type, ADBCollection> collections) { }
            public string ReadSystemVersion(Session session) => "test-1.0";
            public void EnqueueCommit(PersistenceBatch batch, bool waitForCompletion) { }
            public void FlushAndWait() { }
            public void Dispose() { }
        }

        [Fact]
        public void LocaleNormalizationHandlesAliases()
        {
            Assert.Equal("zh-CN", SystemSnapshotCodec.NormalizeLocale("Chinese"));
            Assert.Equal("zh-CN", SystemSnapshotCodec.NormalizeLocale("zh"));
            Assert.Equal("zh-CN", SystemSnapshotCodec.NormalizeLocale("zh-CN"));
            Assert.Equal("zh-CN", SystemSnapshotCodec.NormalizeLocale("zh_Hans"));
            Assert.Equal("zh-CN", SystemSnapshotCodec.NormalizeLocale("简体中文"));

            Assert.Equal("en-US", SystemSnapshotCodec.NormalizeLocale("English"));
            Assert.Equal("en-US", SystemSnapshotCodec.NormalizeLocale("en"));
            Assert.Equal("en-US", SystemSnapshotCodec.NormalizeLocale("en-US"));
            Assert.Equal(string.Empty, SystemSnapshotCodec.NormalizeLocale(""));
            Assert.Equal(string.Empty, SystemSnapshotCodec.NormalizeLocale(null));

            Assert.True(SystemSnapshotCodec.IsChineseLocale("Chinese"));
            Assert.True(SystemSnapshotCodec.IsChineseLocale("zh-CN"));
            Assert.False(SystemSnapshotCodec.IsChineseLocale("English"));
            Assert.False(SystemSnapshotCodec.IsChineseLocale("en-US"));
        }

        [Fact]
        public void SnapshotLocalizationsApplyAndRevertCleanly()
        {
            string tempSnapshot = Path.Combine(Path.GetTempPath(), $"zircon-l10n-{Guid.NewGuid():N}.snapshot");
            try
            {
                using (Session exportSession = new(SessionMode.System, new EmptySystemBackend()))
                {
                    exportSession.Initialize(typeof(ItemInfo).Assembly);

                    MapInfo map = exportSession.GetCollection<MapInfo>().CreateNewObject();
                    map.FileName = "0";
                    map.Description = "Bichon Town";

                    ItemInfo item = exportSession.GetCollection<ItemInfo>().CreateNewObject();
                    item.ItemName = "Wooden Sword";
                    item.Description = "A simple wooden practice sword.";

                    List<LocalizationRecord> records =
                    [
                        new LocalizationRecord(nameof(MapInfo), map.Index, nameof(MapInfo.Description), "zh-CN", "比奇城"),
                        new LocalizationRecord(nameof(ItemInfo), item.Index, nameof(ItemInfo.ItemName), "zh-CN", "木剑"),
                        new LocalizationRecord(nameof(ItemInfo), item.Index, nameof(ItemInfo.Description), "zh-CN", "一把简单的木制练习剑。")
                    ];

                    SystemSnapshotCodec.Export(exportSession, records, tempSnapshot);
                }

                using Session clientSession = new(SessionMode.System, new EmptySystemBackend());
                clientSession.Initialize(typeof(ItemInfo).Assembly);

                SnapshotLoadResult loaded = SystemSnapshotCodec.LoadIntoSession(tempSnapshot, clientSession, clientSession.GetAllCollections());
                MapInfo loadedMap = clientSession.GetCollection<MapInfo>().Binding.Single();
                ItemInfo loadedItem = clientSession.GetCollection<ItemInfo>().Binding.Single();

                Assert.Equal("Bichon Town", loadedMap.Description);
                Assert.Equal("Wooden Sword", loadedItem.ItemName);

                int appliedZh = SystemSnapshotCodec.ApplyLocalizations(clientSession.GetAllCollections(), loaded.Localizations, "Chinese");
                Assert.Equal(3, appliedZh);
                Assert.Equal("比奇城", loadedMap.Description);
                Assert.Equal("木剑", loadedItem.ItemName);
                Assert.Equal("一把简单的木制练习剑。", loadedItem.Description);

                int appliedEn = SystemSnapshotCodec.ApplyLocalizations(clientSession.GetAllCollections(), loaded.Localizations, "English");
                Assert.Equal(0, appliedEn);
                Assert.Equal("Bichon Town", loadedMap.Description);
                Assert.Equal("Wooden Sword", loadedItem.ItemName);
                Assert.Equal("A simple wooden practice sword.", loadedItem.Description);
            }
            finally
            {
                if (File.Exists(tempSnapshot))
                    File.Delete(tempSnapshot);
            }
        }

        [Fact]
        public void ChineseTimeFormatAndCjkLineBreakingWork()
        {
            TimeSpan longDuration = new(1, 2, 0, 0);
            Assert.Equal("1天2小时", Functions.ToString(longDuration, details: true, small: false, useChinese: true));
            Assert.Equal("1天2时", Functions.ToString(longDuration, details: true, small: true, useChinese: true));

            TimeSpan shortDuration = new(0, 0, 3, 4);
            Assert.Equal("3分钟4秒", Functions.ToString(shortDuration, details: true, small: false, useChinese: true));
            Assert.Equal("3分4秒", Functions.ToString(shortDuration, details: true, small: true, useChinese: true));

            string longChinese = "沙巴克攻城战即将开始请各位勇士前往盟重土城集结准备迎战";
            string wrapped = Functions.BreakStringIntoLines(longChinese, 12);
            string[] lines = wrapped.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            Assert.True(lines.Length >= 3, $"Expected >= 3 wrapped CJK lines, got {lines.Length}: {wrapped}");
            Assert.Equal(longChinese, wrapped.Replace("\r\n", string.Empty).Replace("\n", string.Empty));
        }

        [Fact]
        public void ClientLocalizationCoversAllLocalizedEnumsFlagsCategoriesAndKeys()
        {
            ClientStringMessages previousLanguage = CEnvir.Language;
            try
            {
                ClientChineseMessages chinese = new();
                CEnvir.Language = chinese;
                ClientLocalization.Apply(chinese);

                Type[] enumTypes =
                [
                    typeof(AttackMode),
                    typeof(PetMode),
                    typeof(GroupLootMode),
                    typeof(RequiredGender),
                    typeof(ItemType),
                    typeof(MarketPlaceSort),
                    typeof(DungeonFinderSort),
                    typeof(Rarity),
                    typeof(Element),
                    typeof(GuildPermission),
                    typeof(KeyBindAction),
                    typeof(ChatMode),
                    typeof(OnlineState),
                    typeof(MagicSchool),
                    typeof(MagicProperty),
                    typeof(InstanceType),
                    typeof(CurrencyCategory),
                    typeof(NPCCategory),
                    typeof(QuestType),
                    typeof(MilestoneGrade),
                    typeof(RefineType),
                    typeof(RefineQuality),
                    typeof(TimeOfDay),
                    typeof(SpellKey),
                    typeof(RequiredClass),
                    typeof(MirClass),
                    typeof(MirGender)
                ];

                foreach (Type enumType in enumTypes)
                {
                    foreach (Enum value in Enum.GetValues(enumType))
                    {
                        string text = ClientLocalization.GetEnumDescription(value);
                        Assert.False(string.IsNullOrWhiteSpace(text), $"{enumType.Name}.{value} produced empty description.");
                        Assert.True(ContainsCjk(text), $"{enumType.Name}.{value} -> '{text}' is missing Chinese characters.");
                    }
                }

                string combinedZh = ClientLocalization.GetEnumDescription(GuildPermission.AddMember | GuildPermission.Storage);
                Assert.Contains("、", combinedZh);
                Assert.Contains("招收成员", combinedZh);
                Assert.Contains("行会仓库", combinedZh);

                foreach (BuffType buff in Enum.GetValues<BuffType>())
                {
                    string title = ClientLocalization.GetBuffTitle(buff);
                    Assert.False(string.IsNullOrWhiteSpace(title), $"BuffType.{buff} produced empty title.");
                    Assert.True(ContainsCjk(title), $"BuffType.{buff} -> '{title}' is missing Chinese characters.");
                }

                foreach (string category in new[] { "Windows", "Menus", "Functions", "Actions", "Items", "Magic", "Spells", "Chat", "Misc" })
                {
                    string localized = ClientLocalization.GetKeyBindCategory(category);
                    Assert.True(ContainsCjk(localized), $"KeyBind category '{category}' -> '{localized}' missing CJK.");
                }

                foreach (Keys key in new[]
                {
                    Keys.None, Keys.Back, Keys.Space, Keys.Return, Keys.Capital,
                    Keys.Scroll, Keys.NumLock, Keys.Prior, Keys.Next, Keys.Insert, Keys.Delete,
                    Keys.Multiply, Keys.Add, Keys.Subtract, Keys.Decimal, Keys.Divide
                })
                {
                    string keyName = ClientLocalization.GetKeyName(key);
                    Assert.True(ContainsCjk(keyName), $"Keys.{key} -> '{keyName}' missing CJK.");
                }

                string combo = ClientLocalization.FormatKeyCombination(true, false, true, Keys.Space);
                Assert.Equal("Ctrl + Shift + 空格", combo);

                CEnvir.Language = new ClientEnglishMessages();
                string combinedEn = ClientLocalization.GetEnumDescription(GuildPermission.AddMember | GuildPermission.Storage);
                Assert.Contains(", ", combinedEn);
                Assert.NotEqual(GuildPermission.None.ToString(), combinedEn);
            }
            finally
            {
                CEnvir.Language = previousLanguage;
                if (previousLanguage != null)
                    ClientLocalization.Apply(previousLanguage);
            }
        }

        [Fact]
        public void ClientAndServerChineseMessagesAreCompleteWithPlaceholderParity()
        {
            VerifyStringMessagePair(typeof(ClientStringMessages), new ClientEnglishMessages(), new ClientChineseMessages());
            VerifyStringMessagePair(typeof(ServerStringMessages), new ServerEnglishMessages(), new ServerChineseMessages());
        }

        private static void VerifyStringMessagePair(Type baseType, object englishObj, object chineseObj)
        {
            HashSet<string> nonCjkAllowedKeys = new(StringComparer.Ordinal)
            {
                nameof(ClientStringMessages.BigMapNPCTabLabel),
                nameof(ClientStringMessages.CommonControlConfigWindowTargetColoursTabNPCLabel),
                nameof(ClientStringMessages.ConsignmentDialogResultCount),
                nameof(ClientStringMessages.InventoryWeightFormat),
                nameof(ClientStringMessages.CompanionHungerFormat),
                nameof(ClientStringMessages.DebugDpsFormat),
                nameof(ClientStringMessages.QuestTaskInMapFormat),
                nameof(ClientStringMessages.CommonProgressOfFormat),
                nameof(ClientStringMessages.CommunicationMailDateFormat),
                nameof(ClientStringMessages.MilestoneTaskProgressFormat)
            };

            PropertyInfo[] props = baseType
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.PropertyType == typeof(string) && p.CanRead)
                .ToArray();

            Assert.True(props.Length > 50, $"Expected > 50 properties on {baseType.FullName}");

            foreach (PropertyInfo prop in props)
            {
                string en = prop.GetValue(englishObj) as string;
                string zh = prop.GetValue(chineseObj) as string;

                Assert.False(string.IsNullOrWhiteSpace(en), $"{baseType.FullName}.{prop.Name} is empty in EnglishMessages.");
                Assert.False(string.IsNullOrWhiteSpace(zh), $"{baseType.FullName}.{prop.Name} is empty in ChineseMessages.");

                HashSet<string> enPlaceholders = ExtractPlaceholderIndices(en);
                HashSet<string> zhPlaceholders = ExtractPlaceholderIndices(zh);
                Assert.True(
                    enPlaceholders.SetEquals(zhPlaceholders),
                    $"{baseType.FullName}.{prop.Name} placeholder mismatch. EN=[{string.Join(",", enPlaceholders)}] ZH=[{string.Join(",", zhPlaceholders)}]");

                if (zhPlaceholders.Count > 0)
                {
                    object[] dummyArgs = Enumerable.Range(0, zhPlaceholders.Max(int.Parse) + 1)
                        .Select(i => prop.Name.Contains("Time", StringComparison.OrdinalIgnoreCase) && zh.Contains(":hh", StringComparison.Ordinal)
                            ? (object)TimeSpan.FromMinutes(i + 1)
                            : (object)1)
                        .ToArray();
                    _ = string.Format(zh, dummyArgs);
                }

                if (!nonCjkAllowedKeys.Contains(prop.Name))
                {
                    Assert.True(
                        ContainsCjk(zh),
                        $"{baseType.FullName}.{prop.Name} -> '{zh}' does not contain Chinese characters.");
                }
            }
        }

        [Fact]
        public void DrawTextExtensionsCjkWrappingAndInlineMarkupRegions()
        {
            string link = "前往沙巴克";
            string text = $"欢迎来到比奇城，如果你已经准备好了可以点击{link}继续接下来的挑战与冒险。";
            int index = text.IndexOf(link, StringComparison.Ordinal);

            using UiFont font = new("Tahoma", 10F, UiFontStyle.Regular);
            List<ButtonInfo> regions = DrawTextExtensions.GetWordRegionsNew(
                text,
                font,
                UiTextFormatFlags.WordBreak,
                width: 90,
                index: index,
                length: link.Length);

            Assert.NotEmpty(regions);
            int totalCovered = regions.Sum(r => r.Length);
            Assert.Equal(link.Length, totalCovered);
            Assert.All(regions, r =>
            {
                Assert.True(r.Region.Width > 0, "Expected positive region width.");
                Assert.True(r.Region.Height > 0, "Expected positive region height.");
            });

            List<ButtonInfo> fullWrapped = DrawTextExtensions.GetWordRegionsNew(
                text,
                font,
                UiTextFormatFlags.WordBreak,
                width: 90,
                index: 0,
                length: text.Length);

            Assert.True(fullWrapped.Select(r => r.Region.Y).Distinct().Count() >= 2, "Expected continuous CJK text to wrap across multiple Y coordinates.");
        }

        [Fact]
        public void ZhCnLocalizationPackFilesAreValidAndComplete()
        {
            string root = FindRepoRoot();
            string packDir = Path.Combine(root, "Localization", "zh-CN");
            Assert.True(Directory.Exists(packDir), $"Missing localization directory: {packDir}");

            string[] expectedFiles =
            [
                "world_core.json",
                "magics.json",
                "items.json",
                "map_regions.json",
                "npc_pages.json",
                "quests.json"
            ];

            HashSet<(string EntityType, int EntityIndex, string FieldName)> seen = new();
            int totalEntries = 0;

            foreach (string fileName in expectedFiles)
            {
                string fullPath = Path.Combine(packDir, fileName);
                Assert.True(File.Exists(fullPath), $"Missing localization file: {fullPath}");

                using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(fullPath));
                string locale = doc.RootElement.GetProperty("locale").GetString();
                Assert.Equal("zh-CN", SystemSnapshotCodec.NormalizeLocale(locale));

                foreach (JsonElement item in doc.RootElement.GetProperty("entries").EnumerateArray())
                {
                    string entityType = item.GetProperty("entityType").GetString();
                    int entityIndex = item.GetProperty("entityIndex").GetInt32();
                    string fieldName = item.GetProperty("fieldName").GetString();
                    string value = item.GetProperty("value").GetString();

                    Assert.False(string.IsNullOrWhiteSpace(entityType));
                    Assert.False(string.IsNullOrWhiteSpace(fieldName));
                    Assert.False(string.IsNullOrWhiteSpace(value), $"{fileName}: Empty value for {entityType}[{entityIndex}].{fieldName}");

                    Assert.False(
                        entityType.Equals(nameof(MapInfo), StringComparison.OrdinalIgnoreCase) &&
                        fieldName.Equals(nameof(MapInfo.FileName), StringComparison.OrdinalIgnoreCase),
                        $"{fileName}: MapInfo.FileName must not be localized.");

                    Assert.False(
                        entityType.Equals(nameof(NPCPage), StringComparison.OrdinalIgnoreCase) &&
                        (fieldName.Equals(nameof(NPCPage.Arguments), StringComparison.OrdinalIgnoreCase) ||
                         fieldName.Equals(nameof(NPCPage.Description), StringComparison.OrdinalIgnoreCase)),
                        $"{fileName}: NPCPage.{fieldName} must not be localized.");

                    Assert.True(seen.Add((entityType, entityIndex, fieldName)), $"{fileName}: Duplicate key ({entityType}, {entityIndex}, {fieldName})");
                    totalEntries++;

                    if (entityType.Equals(nameof(NPCPage), StringComparison.OrdinalIgnoreCase) &&
                        fieldName.Equals(nameof(NPCPage.Say), StringComparison.OrdinalIgnoreCase))
                    {
                        foreach (Match m in UnmatchedButtonOpenRegex.Matches(value))
                        {
                            Assert.Contains(":", m.Value);
                        }

                        Assert.True(ContainsCjk(value), $"{fileName}: NPCPage[{entityIndex}].Say missing Chinese text: {value}");
                    }
                }
            }

            Assert.Equal(6412, totalEntries);
        }
    }
}
