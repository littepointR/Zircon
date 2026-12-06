using Client.UserModels;
using Library.MirDB;
using Library.Persistence;
using MirDB;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Client.Envir
{
    public sealed class ClientSettingsDocument
    {
        public int SchemaVersion { get; set; } = 1;
        public List<KeyBindDto> KeyBinds { get; set; } = new();
        public List<WindowSettingDto> WindowSettings { get; set; } = new();
        public List<ChatTabControlDto> ChatTabControls { get; set; } = new();
    }

    public sealed class KeyBindDto
    {
        public string Category { get; set; } = string.Empty;
        public KeyBindAction Action { get; set; }
        public bool Control1 { get; set; }
        public bool Alt1 { get; set; }
        public bool Shift1 { get; set; }
        public Keys Key1 { get; set; }
        public bool Control2 { get; set; }
        public bool Alt2 { get; set; }
        public bool Shift2 { get; set; }
        public Keys Key2 { get; set; }
    }

    public sealed class WindowSettingDto
    {
        public WindowType Window { get; set; }
        public int ResolutionWidth { get; set; }
        public int ResolutionHeight { get; set; }
        public bool Visible { get; set; }
        public int LocationX { get; set; }
        public int LocationY { get; set; }
        public int SizeWidth { get; set; }
        public int SizeHeight { get; set; }
        public int Extra { get; set; }
        public int Extra2 { get; set; }
    }

    public sealed class ChatTabControlDto
    {
        public int ResolutionWidth { get; set; }
        public int ResolutionHeight { get; set; }
        public int LocationX { get; set; }
        public int LocationY { get; set; }
        public int SizeWidth { get; set; }
        public int SizeHeight { get; set; }
        public int SelectedPageIndex { get; set; } = -1;
        public List<ChatTabPageDto> Controls { get; set; } = new();
    }

    public sealed class ChatTabPageDto
    {
        public string Name { get; set; } = string.Empty;
        public bool Transparent { get; set; }
        public bool Alert { get; set; }
        public bool HideTab { get; set; }
        public bool ReverseList { get; set; }
        public bool CleanUp { get; set; }
        public bool FadeOut { get; set; }
        public bool LocalChat { get; set; }
        public bool WhisperChat { get; set; }
        public bool GroupChat { get; set; }
        public bool GuildChat { get; set; }
        public bool ShoutChat { get; set; }
        public bool GlobalChat { get; set; }
        public bool ObserverChat { get; set; }
        public bool HintChat { get; set; }
        public bool SystemChat { get; set; }
        public bool GainsChat { get; set; }
    }

    public static class ClientUserSettingsStore
    {
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() }
        };

        public static ClientSettingsDocument CaptureFromCollections(IReadOnlyDictionary<Type, ADBCollection> collections)
        {
            ArgumentNullException.ThrowIfNull(collections);

            ClientSettingsDocument doc = new ClientSettingsDocument();

            if (collections.TryGetValue(typeof(KeyBindInfo), out ADBCollection keyCol))
            {
                foreach (KeyBindInfo bind in keyCol.EnumerateObjects().OfType<KeyBindInfo>())
                {
                    if (bind.IsTemporary) continue;
                    doc.KeyBinds.Add(new KeyBindDto
                    {
                        Category = bind.Category ?? string.Empty,
                        Action = bind.Action,
                        Control1 = bind.Control1,
                        Alt1 = bind.Alt1,
                        Shift1 = bind.Shift1,
                        Key1 = bind.Key1,
                        Control2 = bind.Control2,
                        Alt2 = bind.Alt2,
                        Shift2 = bind.Shift2,
                        Key2 = bind.Key2,
                    });
                }
            }

            if (collections.TryGetValue(typeof(WindowSetting), out ADBCollection winCol))
            {
                foreach (WindowSetting ws in winCol.EnumerateObjects().OfType<WindowSetting>())
                {
                    if (ws.IsTemporary) continue;
                    doc.WindowSettings.Add(new WindowSettingDto
                    {
                        Window = ws.Window,
                        ResolutionWidth = ws.Resolution.Width,
                        ResolutionHeight = ws.Resolution.Height,
                        Visible = ws.Visible,
                        LocationX = ws.Location.X,
                        LocationY = ws.Location.Y,
                        SizeWidth = ws.Size.Width,
                        SizeHeight = ws.Size.Height,
                        Extra = ws.Extra,
                        Extra2 = ws.Extra2,
                    });
                }
            }

            if (collections.TryGetValue(typeof(ChatTabControlSetting), out ADBCollection ctrlCol))
            {
                foreach (ChatTabControlSetting ctrl in ctrlCol.EnumerateObjects().OfType<ChatTabControlSetting>())
                {
                    if (ctrl.IsTemporary) continue;
                    ChatTabControlDto ctrlDto = new ChatTabControlDto
                    {
                        ResolutionWidth = ctrl.Resolution.Width,
                        ResolutionHeight = ctrl.Resolution.Height,
                        LocationX = ctrl.Location.X,
                        LocationY = ctrl.Location.Y,
                        SizeWidth = ctrl.Size.Width,
                        SizeHeight = ctrl.Size.Height,
                        SelectedPageIndex = -1,
                    };

                    if (ctrl.Controls != null)
                    {
                        for (int i = 0; i < ctrl.Controls.Count; i++)
                        {
                            ChatTabPageSetting page = ctrl.Controls[i];
                            if (page.IsTemporary) continue;
                            if (ctrl.SelectedPage == page)
                                ctrlDto.SelectedPageIndex = ctrlDto.Controls.Count;

                            ctrlDto.Controls.Add(new ChatTabPageDto
                            {
                                Name = page.Name ?? string.Empty,
                                Transparent = page.Transparent,
                                Alert = page.Alert,
                                HideTab = page.HideTab,
                                ReverseList = page.ReverseList,
                                CleanUp = page.CleanUp,
                                FadeOut = page.FadeOut,
                                LocalChat = page.LocalChat,
                                WhisperChat = page.WhisperChat,
                                GroupChat = page.GroupChat,
                                GuildChat = page.GuildChat,
                                ShoutChat = page.ShoutChat,
                                GlobalChat = page.GlobalChat,
                                ObserverChat = page.ObserverChat,
                                HintChat = page.HintChat,
                                SystemChat = page.SystemChat,
                                GainsChat = page.GainsChat,
                            });
                        }
                    }

                    doc.ChatTabControls.Add(ctrlDto);
                }
            }

            return doc;
        }

        public static void SaveToFile(string path, ClientSettingsDocument doc)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(path);
            ArgumentNullException.ThrowIfNull(doc);

            string fullPath = Path.GetFullPath(path);
            string dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            string json = JsonSerializer.Serialize(doc, JsonOptions);
            string tempPath = fullPath + ".TMP";
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, fullPath, overwrite: true);
        }

        public static ClientSettingsDocument ReadFromFile(string path)
        {
            string json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<ClientSettingsDocument>(json, JsonOptions) ?? new ClientSettingsDocument();
        }

        public static void ApplyToCollections(
            ClientSettingsDocument doc,
            Session session,
            IReadOnlyDictionary<Type, ADBCollection> collections)
        {
            ArgumentNullException.ThrowIfNull(doc);
            ArgumentNullException.ThrowIfNull(session);
            ArgumentNullException.ThrowIfNull(collections);

            if (collections.TryGetValue(typeof(KeyBindInfo), out ADBCollection keyCol))
            {
                List<(int Index, object[] Values)> rows = new List<(int, object[])>(doc.KeyBinds.Count);
                int idx = 1;
                foreach (KeyBindDto dto in doc.KeyBinds)
                {
                    object[] vals = BuildRowValues(keyCol.EntityMapping, name => name switch
                    {
                        nameof(KeyBindInfo.Category) => dto.Category ?? string.Empty,
                        nameof(KeyBindInfo.Action) => (int)dto.Action,
                        nameof(KeyBindInfo.Control1) => dto.Control1,
                        nameof(KeyBindInfo.Alt1) => dto.Alt1,
                        nameof(KeyBindInfo.Shift1) => dto.Shift1,
                        nameof(KeyBindInfo.Key1) => (int)dto.Key1,
                        nameof(KeyBindInfo.Control2) => dto.Control2,
                        nameof(KeyBindInfo.Alt2) => dto.Alt2,
                        nameof(KeyBindInfo.Shift2) => dto.Shift2,
                        nameof(KeyBindInfo.Key2) => (int)dto.Key2,
                        _ => null
                    });
                    rows.Add((idx++, vals));
                }

                keyCol.LoadFromRows(rows.Count, rows, session);
            }

            if (collections.TryGetValue(typeof(WindowSetting), out ADBCollection winCol))
            {
                List<(int Index, object[] Values)> rows = new List<(int, object[])>(doc.WindowSettings.Count);
                int idx = 1;
                foreach (WindowSettingDto dto in doc.WindowSettings)
                {
                    object[] vals = BuildRowValues(winCol.EntityMapping, name => name switch
                    {
                        nameof(WindowSetting.Window) => (int)dto.Window,
                        nameof(WindowSetting.Resolution) => new Size(dto.ResolutionWidth, dto.ResolutionHeight),
                        nameof(WindowSetting.Visible) => dto.Visible,
                        nameof(WindowSetting.Location) => new Point(dto.LocationX, dto.LocationY),
                        nameof(WindowSetting.Size) => new Size(dto.SizeWidth, dto.SizeHeight),
                        nameof(WindowSetting.Extra) => dto.Extra,
                        nameof(WindowSetting.Extra2) => dto.Extra2,
                        _ => null
                    });
                    rows.Add((idx++, vals));
                }

                winCol.LoadFromRows(rows.Count, rows, session);
            }

            if (collections.TryGetValue(typeof(ChatTabControlSetting), out ADBCollection ctrlCol) &&
                collections.TryGetValue(typeof(ChatTabPageSetting), out ADBCollection pageCol))
            {
                List<(int Index, object[] Values)> ctrlRows = new List<(int, object[])>(doc.ChatTabControls.Count);
                List<(int Index, object[] Values)> pageRows = new List<(int, object[])>();

                int ctrlIdx = 1;
                int pageIdx = 1;

                foreach (ChatTabControlDto cDto in doc.ChatTabControls)
                {
                    int currentCtrlIdx = ctrlIdx++;
                    int selectedPageGlobalIdx = 0;

                    for (int p = 0; p < cDto.Controls.Count; p++)
                    {
                        ChatTabPageDto pDto = cDto.Controls[p];
                        int currentPageIdx = pageIdx++;
                        if (p == cDto.SelectedPageIndex)
                            selectedPageGlobalIdx = currentPageIdx;

                        object[] pVals = BuildRowValues(pageCol.EntityMapping, name => name switch
                        {
                            nameof(ChatTabPageSetting.Parent) => currentCtrlIdx,
                            nameof(ChatTabPageSetting.Name) => pDto.Name ?? string.Empty,
                            nameof(ChatTabPageSetting.Transparent) => pDto.Transparent,
                            nameof(ChatTabPageSetting.Alert) => pDto.Alert,
                            nameof(ChatTabPageSetting.HideTab) => pDto.HideTab,
                            nameof(ChatTabPageSetting.ReverseList) => pDto.ReverseList,
                            nameof(ChatTabPageSetting.CleanUp) => pDto.CleanUp,
                            nameof(ChatTabPageSetting.FadeOut) => pDto.FadeOut,
                            nameof(ChatTabPageSetting.LocalChat) => pDto.LocalChat,
                            nameof(ChatTabPageSetting.WhisperChat) => pDto.WhisperChat,
                            nameof(ChatTabPageSetting.GroupChat) => pDto.GroupChat,
                            nameof(ChatTabPageSetting.GuildChat) => pDto.GuildChat,
                            nameof(ChatTabPageSetting.ShoutChat) => pDto.ShoutChat,
                            nameof(ChatTabPageSetting.GlobalChat) => pDto.GlobalChat,
                            nameof(ChatTabPageSetting.ObserverChat) => pDto.ObserverChat,
                            nameof(ChatTabPageSetting.HintChat) => pDto.HintChat,
                            nameof(ChatTabPageSetting.SystemChat) => pDto.SystemChat,
                            nameof(ChatTabPageSetting.GainsChat) => pDto.GainsChat,
                            _ => null
                        });
                        pageRows.Add((currentPageIdx, pVals));
                    }

                    object[] cVals = BuildRowValues(ctrlCol.EntityMapping, name => name switch
                    {
                        nameof(ChatTabControlSetting.Resolution) => new Size(cDto.ResolutionWidth, cDto.ResolutionHeight),
                        nameof(ChatTabControlSetting.Location) => new Point(cDto.LocationX, cDto.LocationY),
                        nameof(ChatTabControlSetting.Size) => new Size(cDto.SizeWidth, cDto.SizeHeight),
                        nameof(ChatTabControlSetting.SelectedPage) => selectedPageGlobalIdx,
                        _ => null
                    });
                    ctrlRows.Add((currentCtrlIdx, cVals));
                }

                ctrlCol.LoadFromRows(ctrlRows.Count, ctrlRows, session);
                pageCol.LoadFromRows(pageRows.Count, pageRows, session);
            }
        }

        private static object[] BuildRowValues(DBMapping mapping, Func<string, object> selector)
        {
            object[] values = new object[mapping.Properties.Count];
            for (int i = 0; i < mapping.Properties.Count; i++)
                values[i] = selector(mapping.Properties[i].PropertyName);
            return values;
        }
    }

    public sealed class ClientSessionBackend : ISessionStorageBackend
    {
        private readonly string _dataDir;
        private string _locale;
        private readonly string _settingsJsonPath;
        private IReadOnlyList<LocalizationRecord> _loadedLocalizations = Array.Empty<LocalizationRecord>();
        private IReadOnlyDictionary<Type, ADBCollection> _collections;

        public ClientSessionBackend(string dataDir, string locale)
        {
            _dataDir = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, dataDir));
            _locale = SystemSnapshotCodec.NormalizeLocale(locale);
            _settingsJsonPath = Path.Combine(_dataDir, "ClientSettings.json");
        }

        public bool SupportsIncrementalDeltas => false;

        public void Initialize(Session session, IReadOnlyDictionary<Type, ADBCollection> collections)
        {
            _collections = collections;
        }

        public bool LoadSystem(Session session, IReadOnlyDictionary<Type, ADBCollection> collections)
        {
            string snapshotPath = Path.Combine(_dataDir, "System.snapshot");
            if (File.Exists(snapshotPath))
            {
                SnapshotLoadResult result = SystemSnapshotCodec.LoadIntoSession(snapshotPath, session, collections);
                _loadedLocalizations = result.Localizations;
                return true;
            }

            string legacySystemPath = Path.Combine(_dataDir, "System.db");
            if (!File.Exists(legacySystemPath))
                return false;

            using Session legacy = new Session(SessionMode.None, _dataDir + Path.DirectorySeparatorChar) { BackUp = false };
            legacy.Initialize(session.Assemblies);

            IReadOnlyDictionary<Type, ADBCollection> legacyCols = legacy.GetAllCollections();
            foreach (KeyValuePair<Type, ADBCollection> pair in collections)
            {
                if (!pair.Value.IsSystemCollection) continue;
                if (!legacyCols.TryGetValue(pair.Key, out ADBCollection srcCol)) continue;

                TableDelta full = srcCol.CaptureDelta(fullSnapshot: true, resetDirtyState: false);
                IEnumerable<(int Index, object[] Values)> rows = full.Upserts.Select(r => (r.Index, r.Values));
                pair.Value.LoadFromRows(full.NextIndex, rows, session);
            }

            return true;
        }

        public void ApplyActiveLocale(IReadOnlyDictionary<Type, ADBCollection> collections)
        {
            SystemSnapshotCodec.ApplyLocalizations(collections, _loadedLocalizations, _locale);
        }

        public void SetLocale(string locale, IReadOnlyDictionary<Type, ADBCollection> collections)
        {
            _locale = SystemSnapshotCodec.NormalizeLocale(locale);
            ApplyActiveLocale(collections ?? _collections);
        }

        public void LoadUsers(Session session, IReadOnlyDictionary<Type, ADBCollection> collections)
        {
            if (File.Exists(_settingsJsonPath))
            {
                ClientSettingsDocument doc = ClientUserSettingsStore.ReadFromFile(_settingsJsonPath);
                ClientUserSettingsStore.ApplyToCollections(doc, session, collections);
                return;
            }

            string legacyUsersPath = Path.Combine(_dataDir, "Users.db");
            if (!File.Exists(legacyUsersPath))
                return;

            // One-time read-only migration from legacy MirDB Users.db to JSON settings.
            string tempDir = Path.Combine(Path.GetTempPath(), "ZirconClientSettingsMig-" + Guid.NewGuid().ToString("N")) + Path.DirectorySeparatorChar;
            try
            {
                Directory.CreateDirectory(tempDir);
                File.Copy(legacyUsersPath, Path.Combine(tempDir, "Users.db"), overwrite: true);

                using Session legacy = new Session(SessionMode.Users, tempDir, Path.Combine(tempDir, "Backup") + Path.DirectorySeparatorChar) { BackUp = false };
                legacy.Initialize(session.Assemblies);

                ClientSettingsDocument migratedDoc = ClientUserSettingsStore.CaptureFromCollections(legacy.GetAllCollections());
                ClientUserSettingsStore.ApplyToCollections(migratedDoc, session, collections);
                ClientUserSettingsStore.SaveToFile(_settingsJsonPath, migratedDoc);
            }
            catch
            {
                // If legacy Users.db cannot be parsed cleanly, start with fresh default settings.
            }
            finally
            {
                try
                {
                    if (Directory.Exists(tempDir))
                        Directory.Delete(tempDir, recursive: true);
                }
                catch
                {
                }
            }
        }

        public string ReadSystemVersion(Session session) => session.SystemDatabaseVersion;

        public void EnqueueCommit(PersistenceBatch batch, bool waitForCompletion)
        {
            if (_collections == null || batch == null || batch.UserDeltas.Count == 0) return;

            ClientSettingsDocument doc = ClientUserSettingsStore.CaptureFromCollections(_collections);
            ClientUserSettingsStore.SaveToFile(_settingsJsonPath, doc);
        }

        public void FlushAndWait()
        {
        }

        public void Dispose()
        {
        }
    }
}
