using Client.Scenes.Views;
using Client.UserModels;
using Library;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using Shared.Rendering.UI;

namespace Client.Envir.Translations
{
    public static class ClientLocalization
    {
        private static readonly Dictionary<Stat, string> ChineseStatTitles = new()
        {
            [Stat.BaseHealth] = "基础生命",
            [Stat.BaseMana] = "基础魔法",
            [Stat.Health] = "生命值",
            [Stat.Mana] = "魔法值",
            [Stat.MinAC] = "物理防御",
            [Stat.MaxAC] = "物理防御",
            [Stat.MinMR] = "魔法防御",
            [Stat.MaxMR] = "魔法防御",
            [Stat.MinDC] = "破坏",
            [Stat.MaxDC] = "破坏",
            [Stat.MinMC] = "自然",
            [Stat.MaxMC] = "自然",
            [Stat.MinSC] = "灵魂",
            [Stat.MaxSC] = "灵魂",
            [Stat.Accuracy] = "准确",
            [Stat.Agility] = "敏捷",
            [Stat.AttackSpeed] = "攻击速度",
            [Stat.Light] = "视野亮度",
            [Stat.Strength] = "强度",
            [Stat.Luck] = "幸运",
            [Stat.FireAttack] = "火",
            [Stat.FireResistance] = "火",
            [Stat.IceAttack] = "冰",
            [Stat.IceResistance] = "冰",
            [Stat.LightningAttack] = "雷",
            [Stat.LightningResistance] = "雷",
            [Stat.WindAttack] = "风",
            [Stat.WindResistance] = "风",
            [Stat.HolyAttack] = "神圣",
            [Stat.HolyResistance] = "神圣",
            [Stat.DarkAttack] = "暗黑",
            [Stat.DarkResistance] = "暗黑",
            [Stat.PhantomAttack] = "幻影",
            [Stat.PhantomResistance] = "幻影",
            [Stat.Comfort] = "舒适度",
            [Stat.LifeSteal] = "吸血",
            [Stat.ExperienceRate] = "经验倍率",
            [Stat.DropRate] = "爆率",
            [Stat.None] = "空属性",
            [Stat.SkillRate] = "技能经验倍率",
            [Stat.PickUpRadius] = "拾取范围",
            [Stat.Healing] = "治疗总量",
            [Stat.HealingCap] = "单次治疗上限",
            [Stat.Invisibility] = "隐身",
            [Stat.FireAffinity] = "元素亲和: 火",
            [Stat.IceAffinity] = "元素亲和: 冰",
            [Stat.LightningAffinity] = "元素亲和: 雷",
            [Stat.WindAffinity] = "元素亲和: 风",
            [Stat.HolyAffinity] = "元素亲和: 神圣",
            [Stat.DarkAffinity] = "元素亲和: 暗黑",
            [Stat.PhantomAffinity] = "元素亲和: 幻影",
            [Stat.ReflectDamage] = "伤害反弹",
            [Stat.Redemption] = "临时豁免惩罚",
            [Stat.HealthPercent] = "生命值",
            [Stat.CriticalChance] = "暴击几率",
            [Stat.SaleBonus5] = "出售收益提升 5%",
            [Stat.SaleBonus10] = "出售收益提升 10%",
            [Stat.SaleBonus15] = "出售收益提升 15%",
            [Stat.SaleBonus20] = "出售收益提升 20%",
            [Stat.MagicShield] = "魔法盾",
            [Stat.Cloak] = "潜行",
            [Stat.CloakDamage] = "潜行伤害",
            [Stat.TheNewBeginning] = "破茧重生次数",
            [Stat.Brown] = "灰名状态，他人可自由攻击你",
            [Stat.PKPoint] = "PK值",
            [Stat.GlobalShout] = "无等级限制全服喊话",
            [Stat.MCPercent] = "自然",
            [Stat.JudgementOfHeaven] = "天打雷劈触发几率",
            [Stat.Transparency] = "破隐透视",
            [Stat.CelestialLight] = "生命恢复",
            [Stat.DarkConversion] = "魔力转化",
            [Stat.RenounceHPLost] = "生命恢复",
            [Stat.BagWeight] = "背包负重",
            [Stat.WearWeight] = "穿戴负重",
            [Stat.HandWeight] = "腕力",
            [Stat.GoldRate] = "金币倍率",
            [Stat.UNUSED1] = "旧持续时间",
            [Stat.AvailableHuntGold] = "可用赏金",
            [Stat.AvailableHuntGoldCap] = "可用赏金上限",
            [Stat.ItemReviveTime] = "复活冷却时间",
            [Stat.MaxRefineChance] = "最大精炼成功率",
            [Stat.CompanionInventory] = "宠物背包空间",
            [Stat.CompanionBagWeight] = "宠物背包负重",
            [Stat.DCPercent] = "破坏",
            [Stat.SCPercent] = "灵魂",
            [Stat.CompanionHunger] = "宠物饱食度",
            [Stat.PetDCPercent] = "宠物破坏",
            [Stat.BossTracker] = "可在大地图追踪首领怪物",
            [Stat.PlayerTracker] = "可在大地图追踪玩家位置",
            [Stat.CompanionRate] = "宠物经验倍率",
            [Stat.WeightRate] = "负重倍率",
            [Stat.MagicDefencePercent] = "魔法防御",
            [Stat.PhysicalDefencePercent] = "物理防御",
            [Stat.ManaPercent] = "魔法值",
            [Stat.RecallSet] = "召集指令: @GroupRecall",
            [Stat.MonsterExperience] = "普通怪物基础经验",
            [Stat.MonsterGold] = "普通怪物基础金币",
            [Stat.MonsterDrop] = "普通怪物基础爆率",
            [Stat.MonsterDamage] = "普通怪物基础伤害",
            [Stat.MonsterHealth] = "普通怪物基础生命",
            [Stat.CompanionCollection] = "强化宠物自动拾取效率",
            [Stat.ProtectionRing] = "护身戒指",
            [Stat.BaseExperienceRate] = "基础经验倍率",
            [Stat.BaseGoldRate] = "基础金币倍率",
            [Stat.BaseDropRate] = "基础爆率",
            [Stat.FrostBiteDamage] = "寒冰掌伤害",
            [Stat.MaxMonsterExperience] = "普通怪物基础经验上限",
            [Stat.MaxMonsterGold] = "普通怪物基础金币上限",
            [Stat.MaxMonsterDrop] = "普通怪物基础爆率上限",
            [Stat.MaxMonsterDamage] = "普通怪物基础伤害上限",
            [Stat.MaxMonsterHealth] = "普通怪物基础生命上限",
            [Stat.CriticalDamage] = "暴击伤害 (PvE)",
            [Stat.Experience] = "经验值",
            [Stat.DeathDrops] = "死亡掉落已启用。",
            [Stat.PhysicalResistance] = "物理",
            [Stat.FragmentRate] = "每枚碎片成功率",
            [Stat.MapSummoning] = "有几率召唤当前地图怪物",
            [Stat.FrostBiteChance] = "冰冻几率",
            [Stat.ParalysisChance] = "麻痹几率",
            [Stat.SlowChance] = "减速几率",
            [Stat.SilenceChance] = "沉默几率",
            [Stat.BlockChance] = "格挡几率",
            [Stat.EvasionChance] = "闪避几率",
            [Stat.PoisonResistance] = "毒物躲避",
            [Stat.Rebirth] = "转生",
            [Stat.Focus] = "专注",
            [Stat.SizePercent] = "体型比例",
            [Stat.GrowthLevel] = "成长等级",
            [Stat.Invincibility] = "免疫所有伤害。",
            [Stat.SuperiorMagicShield] = "护盾吸收能量",
            [Stat.DefensiveMastery] = "防御专精",
            [Stat.SoulResonance] = "你已与另一名玩家建立灵魂共鸣。",
            [Stat.ElementalSwords] = "元素飞剑",
            [Stat.VengeanceResponseChance] = "复仇响应几率",
            [Stat.CraftingSuccess] = "制造成功率",
            [Stat.ThrowDistance] = "抛竿距离",
            [Stat.AutoCast] = "自动施法",
            [Stat.Flexibility] = "韧性",
            [Stat.FloatStrength] = "浮漂强度",
            [Stat.ReelBonus] = "渔轮加成",
            [Stat.NibbleChance] = "咬钩几率",
            [Stat.FinderChance] = "探鱼几率",
            [Stat.Duration] = "持续时间"
        };

        private static readonly Dictionary<string, string> ChineseStatLabels = new()
        {
            ["Spell Power"] = "全系魔法",
            ["E. Atk"] = "元素攻击",
            ["E. Adv"] = "强元素",
            ["E. Dis"] = "弱元素",
            ["Permanent"] = "永久",
            ["{0} or more"] = "{0} 件或以上",
            ["{0} per tick"] = "{0}/跳"
        };

        private static readonly Dictionary<AttackMode, string> ChineseAttackModes = new()
        {
            [AttackMode.Peace] = "攻击模式: 和平",
            [AttackMode.Group] = "攻击模式: 组队",
            [AttackMode.Guild] = "攻击模式: 行会",
            [AttackMode.WarRedBrown] = "攻击模式: 善恶/行会战",
            [AttackMode.All] = "攻击模式: 全体"
        };

        private static readonly Dictionary<PetMode, string> ChinesePetModes = new()
        {
            [PetMode.Both] = "宠物模式: 移动与攻击",
            [PetMode.Move] = "宠物模式: 仅移动",
            [PetMode.Attack] = "宠物模式: 仅攻击",
            [PetMode.PvP] = "宠物模式: PvP",
            [PetMode.None] = "宠物模式: 休息"
        };

        private static readonly Dictionary<GroupLootMode, string> ChineseLootModes = new()
        {
            [GroupLootMode.FreeForAll] = "自由拾取",
            [GroupLootMode.Random] = "随机分配",
            [GroupLootMode.NeedGreed] = "需求 / 贪婪",
            [GroupLootMode.RoundRobin] = "轮流分配"
        };

        private static readonly Dictionary<RequiredGender, string> ChineseRequiredGenders = new()
        {
            [RequiredGender.Male] = "男性",
            [RequiredGender.Female] = "女性",
            [RequiredGender.None] = "不限"
        };

        private static readonly Dictionary<ItemType, string> ChineseItemTypes = new()
        {
            [ItemType.Nothing] = "无",
            [ItemType.Consumable] = "消耗品",
            [ItemType.Weapon] = "武器",
            [ItemType.Armour] = "衣服",
            [ItemType.Torch] = "火把",
            [ItemType.Helmet] = "头盔",
            [ItemType.Necklace] = "项链",
            [ItemType.Bracelet] = "手镯",
            [ItemType.Ring] = "戒指",
            [ItemType.Shoes] = "鞋子",
            [ItemType.Poison] = "毒药",
            [ItemType.Amulet] = "符纸",
            [ItemType.Meat] = "肉类",
            [ItemType.Ore] = "矿石",
            [ItemType.Book] = "技能书",
            [ItemType.Scroll] = "卷轴",
            [ItemType.DarkStone] = "暗黑石",
            [ItemType.RefineSpecial] = "精炼特材",
            [ItemType.HorseArmour] = "马铠",
            [ItemType.Flower] = "鲜花",
            [ItemType.CompanionFood] = "宠物食物",
            [ItemType.CompanionBag] = "宠物背包",
            [ItemType.CompanionHead] = "宠物头饰",
            [ItemType.CompanionBack] = "宠物背饰",
            [ItemType.System] = "系统道具",
            [ItemType.ItemPart] = "物品碎片",
            [ItemType.Emblem] = "徽章",
            [ItemType.Shield] = "盾牌",
            [ItemType.Costume] = "时装",
            [ItemType.Hook] = "鱼钩",
            [ItemType.Float] = "鱼漂",
            [ItemType.Bait] = "鱼饵",
            [ItemType.Finder] = "探鱼器",
            [ItemType.Reel] = "渔轮",
            [ItemType.Currency] = "货币",
            [ItemType.Bundle] = "礼包",
            [ItemType.LootBox] = "宝箱",
            [ItemType.SocketGem] = "宝石"
        };

        private static readonly Dictionary<MarketPlaceSort, string> ChineseMarketSorts = new()
        {
            [MarketPlaceSort.Newest] = "最新上架",
            [MarketPlaceSort.Oldest] = "最早发布",
            [MarketPlaceSort.HighestPrice] = "价格最高",
            [MarketPlaceSort.LowestPrice] = "价格最低"
        };

        private static readonly Dictionary<DungeonFinderSort, string> ChineseDungeonSorts = new()
        {
            [DungeonFinderSort.Name] = "名称",
            [DungeonFinderSort.Level] = "等级",
            [DungeonFinderSort.PlayerCount] = "玩家数量"
        };

        private static readonly Dictionary<Rarity, string> ChineseRarities = new()
        {
            [Rarity.Common] = "普通",
            [Rarity.Superior] = "精良",
            [Rarity.Elite] = "史诗"
        };

        private static readonly Dictionary<Element, string> ChineseElements = new()
        {
            [Element.None] = "无",
            [Element.Fire] = "火",
            [Element.Ice] = "冰",
            [Element.Lightning] = "雷",
            [Element.Wind] = "风",
            [Element.Holy] = "神圣",
            [Element.Dark] = "暗黑",
            [Element.Phantom] = "幻影"
        };

        private static readonly Dictionary<GuildPermission, string> ChineseGuildPermissions = new()
        {
            [GuildPermission.None] = "无",
            [GuildPermission.Leader] = "会长",
            [GuildPermission.EditNotice] = "编辑公告",
            [GuildPermission.AddMember] = "招收成员",
            [GuildPermission.RemoveMember] = "驱逐成员",
            [GuildPermission.Storage] = "行会仓库",
            [GuildPermission.FundsRepair] = "行会资金修理",
            [GuildPermission.FundsMerchant] = "行会资金商店",
            [GuildPermission.FundsMarket] = "行会资金寄售",
            [GuildPermission.StartWar] = "开启行会战"
        };

        private static readonly Dictionary<ChatMode, string> ChineseChatModes = new()
        {
            [ChatMode.Local] = "当前",
            [ChatMode.Whisper] = "私聊",
            [ChatMode.Group] = "组队",
            [ChatMode.Guild] = "行会",
            [ChatMode.Shout] = "喊话",
            [ChatMode.Global] = "全服",
            [ChatMode.Observer] = "观察"
        };

        private static readonly Dictionary<OnlineState, string> ChineseOnlineStates = new()
        {
            [OnlineState.Online] = "在线",
            [OnlineState.Busy] = "忙碌",
            [OnlineState.Away] = "离开",
            [OnlineState.Offline] = "离线"
        };

        private static readonly Dictionary<MagicSchool, string> ChineseMagicSchools = new()
        {
            [MagicSchool.None] = "无",
            [MagicSchool.Passive] = "被动",
            [MagicSchool.Active] = "主动",
            [MagicSchool.Toggle] = "开关",
            [MagicSchool.Fire] = "火系",
            [MagicSchool.Ice] = "冰系",
            [MagicSchool.Lightning] = "雷系",
            [MagicSchool.Wind] = "风系",
            [MagicSchool.Holy] = "神圣",
            [MagicSchool.Dark] = "暗黑",
            [MagicSchool.Phantom] = "幻影",
            [MagicSchool.Physical] = "物理",
            [MagicSchool.Atrocity] = "残暴",
            [MagicSchool.Kill] = "杀戮",
            [MagicSchool.Assassination] = "刺杀",
            [MagicSchool.Horse] = "骑术",
            [MagicSchool.Discipline] = "修炼"
        };

        private static readonly Dictionary<MagicProperty, string> ChineseMagicProperties = new()
        {
            [MagicProperty.None] = "无",
            [MagicProperty.Active] = "主动",
            [MagicProperty.Passive] = "被动",
            [MagicProperty.Augmentation] = "强化",
            [MagicProperty.Toggle] = "开关",
            [MagicProperty.Charge] = "蓄力"
        };

        private static readonly Dictionary<InstanceType, string> ChineseInstanceTypes = new()
        {
            [InstanceType.Player] = "单人副本",
            [InstanceType.Group] = "组队副本",
            [InstanceType.Guild] = "行会副本",
            [InstanceType.Castle] = "城堡副本"
        };

        private static readonly Dictionary<CurrencyCategory, string> ChineseCurrencyCategories = new()
        {
            [CurrencyCategory.Basic] = "基础货币",
            [CurrencyCategory.Player] = "玩家货币",
            [CurrencyCategory.Event] = "活动货币",
            [CurrencyCategory.Map] = "地图货币",
            [CurrencyCategory.Other] = "其他货币"
        };

        private static readonly Dictionary<NPCCategory, string> ChineseNPCCategories = new()
        {
            [NPCCategory.None] = "无",
            [NPCCategory.Store] = "商店",
            [NPCCategory.Equipment] = "装备",
            [NPCCategory.Storage] = "仓库",
            [NPCCategory.Transaction] = "交易",
            [NPCCategory.Teleportation] = "传送",
            [NPCCategory.Helper] = "助手",
            [NPCCategory.Event] = "活动",
            [NPCCategory.Common] = "综合"
        };

        private static readonly Dictionary<QuestType, string> ChineseQuestTypes = new()
        {
            [QuestType.General] = "普通任务",
            [QuestType.Daily] = "日常任务",
            [QuestType.Weekly] = "周常任务",
            [QuestType.Repeatable] = "可重复",
            [QuestType.Story] = "主线任务",
            [QuestType.Account] = "账号任务"
        };

        private static readonly Dictionary<MilestoneGrade, string> ChineseMilestoneGrades = new()
        {
            [MilestoneGrade.Low] = "初级",
            [MilestoneGrade.Medium] = "中级",
            [MilestoneGrade.High] = "高级"
        };

        private static readonly Dictionary<RefineType, string> ChineseRefineTypes = new()
        {
            [RefineType.None] = "无",
            [RefineType.Durability] = "持久",
            [RefineType.DC] = "破坏",
            [RefineType.SpellPower] = "自然/灵魂",
            [RefineType.Fire] = "火元素",
            [RefineType.Ice] = "冰元素",
            [RefineType.Lightning] = "雷元素",
            [RefineType.Wind] = "风元素",
            [RefineType.Holy] = "神圣元素",
            [RefineType.Dark] = "暗黑元素",
            [RefineType.Phantom] = "幻影元素",
            [RefineType.Reset] = "重置",
            [RefineType.Health] = "生命",
            [RefineType.Mana] = "魔法",
            [RefineType.AC] = "防御",
            [RefineType.MR] = "魔防",
            [RefineType.Accuracy] = "准确",
            [RefineType.Agility] = "敏捷",
            [RefineType.DCPercent] = "破坏%",
            [RefineType.SPPercent] = "法术%",
            [RefineType.HealthPercent] = "生命%",
            [RefineType.ManaPercent] = "魔法%"
        };

        private static readonly Dictionary<RefineQuality, string> ChineseRefineQualities = new()
        {
            [RefineQuality.Rush] = "仓促",
            [RefineQuality.Quick] = "快速",
            [RefineQuality.Standard] = "标准",
            [RefineQuality.Careful] = "精细",
            [RefineQuality.Precise] = "完美"
        };

        private static readonly Dictionary<TimeOfDay, string> ChineseTimesOfDay = new()
        {
            [TimeOfDay.Dawn] = "黎明",
            [TimeOfDay.Day] = "白天",
            [TimeOfDay.Dusk] = "黄昏",
            [TimeOfDay.Night] = "夜晚"
        };

        private static readonly Dictionary<string, string> ChineseKeyBindCategories = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Windows"] = "窗口",
            ["Menus"] = "菜单",
            ["Functions"] = "功能",
            ["Actions"] = "操作",
            ["Items"] = "物品",
            ["Magic"] = "技能",
            ["Spells"] = "技能",
            ["Chat"] = "聊天",
            ["Misc"] = "其他"
        };

        private static readonly Dictionary<KeyBindAction, string> ChineseKeyBindActions = new()
        {
            [KeyBindAction.None] = "无",
            [KeyBindAction.ConfigWindow] = "系统设置窗口",
            [KeyBindAction.CharacterWindow] = "角色信息窗口",
            [KeyBindAction.InventoryWindow] = "背包窗口",
            [KeyBindAction.MagicWindow] = "技能列表窗口",
            [KeyBindAction.MagicBarWindow] = "技能快捷栏",
            [KeyBindAction.RankingWindow] = "排行榜窗口",
            [KeyBindAction.GameStoreWindow] = "商城窗口",
            [KeyBindAction.DungeonFinderWindow] = "副本匹配窗口",
            [KeyBindAction.CompanionWindow] = "宠物窗口",
            [KeyBindAction.GroupWindow] = "组队窗口",
            [KeyBindAction.AutoPotionWindow] = "自动喝药窗口",
            [KeyBindAction.StorageWindow] = "仓库窗口",
            [KeyBindAction.BlockListWindow] = "黑名单窗口",
            [KeyBindAction.GuildWindow] = "行会窗口",
            [KeyBindAction.QuestLogWindow] = "任务日志窗口",
            [KeyBindAction.QuestTrackerWindow] = "任务追踪窗口",
            [KeyBindAction.BeltWindow] = "快捷物品栏",
            [KeyBindAction.MapMiniWindow] = "小地图窗口",
            [KeyBindAction.MapBigWindow] = "大地图窗口",
            [KeyBindAction.MailBoxWindow] = "邮箱窗口",
            [KeyBindAction.MailSendWindow] = "发送邮件窗口",
            [KeyBindAction.ChatOptionsWindow] = "聊天设置窗口",
            [KeyBindAction.ExitGameWindow] = "退出游戏窗口",
            [KeyBindAction.ChangeAttackMode] = "切换攻击模式",
            [KeyBindAction.ChangePetMode] = "切换宠物模式",
            [KeyBindAction.GroupAllowSwitch] = "切换允许组队",
            [KeyBindAction.GroupTarget] = "邀请目标入队",
            [KeyBindAction.TradeRequest] = "请求交易",
            [KeyBindAction.TradeAllowSwitch] = "切换允许交易",
            [KeyBindAction.ItemPickUp] = "拾取物品",
            [KeyBindAction.PartnerTeleport] = "夫妻传送",
            [KeyBindAction.MountToggle] = "上马 / 下马",
            [KeyBindAction.AutoRunToggle] = "切换自动奔跑",
            [KeyBindAction.ChangeChatMode] = "切换聊天频道",
            [KeyBindAction.UseBelt01] = "使用快捷栏 1",
            [KeyBindAction.UseBelt02] = "使用快捷栏 2",
            [KeyBindAction.UseBelt03] = "使用快捷栏 3",
            [KeyBindAction.UseBelt04] = "使用快捷栏 4",
            [KeyBindAction.UseBelt05] = "使用快捷栏 5",
            [KeyBindAction.UseBelt06] = "使用快捷栏 6",
            [KeyBindAction.UseBelt07] = "使用快捷栏 7",
            [KeyBindAction.UseBelt08] = "使用快捷栏 8",
            [KeyBindAction.UseBelt09] = "使用快捷栏 9",
            [KeyBindAction.UseBelt10] = "使用快捷栏 10",
            [KeyBindAction.SpellSet01] = "切换技能页 1",
            [KeyBindAction.SpellSet02] = "切换技能页 2",
            [KeyBindAction.SpellSet03] = "切换技能页 3",
            [KeyBindAction.SpellSet04] = "切换技能页 4",
            [KeyBindAction.SpellUse01] = "施放技能 1",
            [KeyBindAction.SpellUse02] = "施放技能 2",
            [KeyBindAction.SpellUse03] = "施放技能 3",
            [KeyBindAction.SpellUse04] = "施放技能 4",
            [KeyBindAction.SpellUse05] = "施放技能 5",
            [KeyBindAction.SpellUse06] = "施放技能 6",
            [KeyBindAction.SpellUse07] = "施放技能 7",
            [KeyBindAction.SpellUse08] = "施放技能 8",
            [KeyBindAction.SpellUse09] = "施放技能 9",
            [KeyBindAction.SpellUse10] = "施放技能 10",
            [KeyBindAction.SpellUse11] = "施放技能 11",
            [KeyBindAction.SpellUse12] = "施放技能 12",
            [KeyBindAction.SpellUse13] = "施放技能 13",
            [KeyBindAction.SpellUse14] = "施放技能 14",
            [KeyBindAction.SpellUse15] = "施放技能 15",
            [KeyBindAction.SpellUse16] = "施放技能 16",
            [KeyBindAction.SpellUse17] = "施放技能 17",
            [KeyBindAction.SpellUse18] = "施放技能 18",
            [KeyBindAction.SpellUse19] = "施放技能 19",
            [KeyBindAction.SpellUse20] = "施放技能 20",
            [KeyBindAction.SpellUse21] = "施放技能 21",
            [KeyBindAction.SpellUse22] = "施放技能 22",
            [KeyBindAction.SpellUse23] = "施放技能 23",
            [KeyBindAction.SpellUse24] = "施放技能 24",
            [KeyBindAction.ToggleItemLock] = "切换物品锁定",
            [KeyBindAction.FortuneWindow] = "福缘宝鉴窗口",
            [KeyBindAction.CurrencyWindow] = "货币窗口",
            [KeyBindAction.FilterDropWindow] = "掉落过滤窗口",
            [KeyBindAction.MenuWindow] = "菜单窗口",
            [KeyBindAction.HelpWindow] = "帮助窗口",
            [KeyBindAction.UNUSED] = "未绑定"
        };

        private static readonly Dictionary<BuffType, string> ChineseBuffTitles = new()
        {
            [BuffType.None] = "无",
            [BuffType.Server] = "服务器增益",
            [BuffType.HuntGold] = "赏金",
            [BuffType.Observable] = "允许观战",
            [BuffType.Brown] = "灰名",
            [BuffType.PKPoint] = "PK值",
            [BuffType.PvPCurse] = "红名诅咒",
            [BuffType.Redemption] = "赎罪",
            [BuffType.Companion] = "宠物",
            [BuffType.Castle] = "城堡增益",
            [BuffType.ItemBuff] = "物品增益",
            [BuffType.ItemBuffPermanent] = "永久物品增益",
            [BuffType.Ranking] = "排行榜增益",
            [BuffType.Developer] = "开发者",
            [BuffType.Veteran] = "老兵增益",
            [BuffType.MapEffect] = "地图效果",
            [BuffType.InstanceEffect] = "副本效果",
            [BuffType.Guild] = "行会增益",
            [BuffType.DeathDrops] = "死亡掉落保护",
            [BuffType.Fame] = "声望",
            [BuffType.RedGem] = "红宝石",
            [BuffType.BlueGem] = "蓝宝石",
            [BuffType.CursedGem] = "诅咒宝石",
            [BuffType.Defiance] = "铁布衫",
            [BuffType.Might] = "破血狂杀",
            [BuffType.Endurance] = "金刚不坏",
            [BuffType.ReflectDamage] = "荆棘反伤",
            [BuffType.Invincibility] = "无敌",
            [BuffType.DefensiveBlow] = "防御重击",
            [BuffType.Dash] = "野蛮冲撞",
            [BuffType.ElementalSwords] = "元素飞剑",
            [BuffType.Renounce] = "以血换魔",
            [BuffType.MagicShield] = "魔法盾",
            [BuffType.JudgementOfHeaven] = "天打雷劈",
            [BuffType.ElementalHurricane] = "元素飓风",
            [BuffType.SuperiorMagicShield] = "强化魔法盾",
            [BuffType.FrostBite] = "寒冰掌",
            [BuffType.Tornado] = "龙卷风",
            [BuffType.Heal] = "治愈术",
            [BuffType.Invisibility] = "隐身术",
            [BuffType.MagicResistance] = "幽灵盾",
            [BuffType.Resilience] = "神圣战甲术",
            [BuffType.ElementalSuperiority] = "强魔震法",
            [BuffType.BloodLust] = "猛虎强势",
            [BuffType.StrengthOfFaith] = "阴阳法环",
            [BuffType.CelestialLight] = "回生术",
            [BuffType.Transparency] = "破隐透视",
            [BuffType.LifeSteal] = "嗜血术",
            [BuffType.Spiritualism] = "灵魂契约",
            [BuffType.SoulResonance] = "灵魂共鸣",
            [BuffType.PoisonousCloud] = "猛毒云",
            [BuffType.FullBloom] = "花开花落",
            [BuffType.WhiteLotus] = "白莲秘术",
            [BuffType.RedLotus] = "红莲秘术",
            [BuffType.Cloak] = "潜行",
            [BuffType.GhostWalk] = "鬼步",
            [BuffType.TheNewBeginning] = "破茧重生",
            [BuffType.DarkConversion] = "暗黑转化",
            [BuffType.DragonRepulse] = "龙啸震退",
            [BuffType.Evasion] = "灵巧闪避",
            [BuffType.RagingWind] = "疾风步",
            [BuffType.LastStand] = "背水一战",
            [BuffType.Concentration] = "凝神聚气",
            [BuffType.MagicWeakness] = "魔法虚弱"
        };

        public static void Apply(StringMessages language)
        {
            if (language is ChineseMessages)
            {
                Stats.TitleResolver = stat => ChineseStatTitles.TryGetValue(stat, out string title) ? title : null;
                Stats.LabelResolver = label => !string.IsNullOrEmpty(label) && ChineseStatLabels.TryGetValue(label, out string mapped) ? mapped : label;
            }
            else
            {
                Stats.TitleResolver = null;
                Stats.LabelResolver = null;
            }
        }

        public static string GetEnumDescription(Enum value)
        {
            if (value == null) return string.Empty;

            if (CEnvir.Language is ChineseMessages)
            {
                switch (value)
                {
                    case AttackMode attackMode when ChineseAttackModes.TryGetValue(attackMode, out string text):
                        return text;
                    case PetMode petMode when ChinesePetModes.TryGetValue(petMode, out string text):
                        return text;
                    case GroupLootMode lootMode when ChineseLootModes.TryGetValue(lootMode, out string text):
                        return text;
                    case RequiredGender requiredGender when ChineseRequiredGenders.TryGetValue(requiredGender, out string text):
                        return text;
                    case ItemType itemType when ChineseItemTypes.TryGetValue(itemType, out string text):
                        return text;
                    case MarketPlaceSort marketSort when ChineseMarketSorts.TryGetValue(marketSort, out string text):
                        return text;
                    case DungeonFinderSort dungeonSort when ChineseDungeonSorts.TryGetValue(dungeonSort, out string text):
                        return text;
                    case Rarity rarity when ChineseRarities.TryGetValue(rarity, out string text):
                        return text;
                    case Element element when ChineseElements.TryGetValue(element, out string text):
                        return text;
                    case GuildPermission guildPermission:
                        return FormatGuildPermission(guildPermission, chinese: true);
                    case KeyBindAction keyBindAction when ChineseKeyBindActions.TryGetValue(keyBindAction, out string text):
                        return text;
                    case ChatMode chatMode when ChineseChatModes.TryGetValue(chatMode, out string text):
                        return text;
                    case OnlineState onlineState when ChineseOnlineStates.TryGetValue(onlineState, out string text):
                        return text;
                    case MagicSchool magicSchool when ChineseMagicSchools.TryGetValue(magicSchool, out string text):
                        return text;
                    case MagicProperty magicProperty when ChineseMagicProperties.TryGetValue(magicProperty, out string text):
                        return text;
                    case InstanceType instanceType when ChineseInstanceTypes.TryGetValue(instanceType, out string text):
                        return text;
                    case CurrencyCategory currencyCategory when ChineseCurrencyCategories.TryGetValue(currencyCategory, out string text):
                        return text;
                    case NPCCategory npcCategory when ChineseNPCCategories.TryGetValue(npcCategory, out string text):
                        return text;
                    case QuestType questType when ChineseQuestTypes.TryGetValue(questType, out string text):
                        return text;
                    case MilestoneGrade milestoneGrade when ChineseMilestoneGrades.TryGetValue(milestoneGrade, out string text):
                        return text;
                    case RefineType refineType when ChineseRefineTypes.TryGetValue(refineType, out string text):
                        return text;
                    case RefineQuality refineQuality when ChineseRefineQualities.TryGetValue(refineQuality, out string text):
                        return text;
                    case TimeOfDay timeOfDay when ChineseTimesOfDay.TryGetValue(timeOfDay, out string text):
                        return text;
                    case SpellKey spellKey:
                        return spellKey == SpellKey.None
                            ? "无"
                            : $"技能\n{((int)spellKey)}";
                    case RequiredClass requiredClass:
                        return FormatRequiredClassChinese(requiredClass);
                    case MirClass mirClass:
                        return CEnvir.Language.GetClassName(mirClass);
                    case MirGender mirGender:
                        return CEnvir.Language.GetGenderName(mirGender);
                }
            }
            else if (value is GuildPermission englishPermission)
            {
                return FormatGuildPermission(englishPermission, chinese: false);
            }

            MemberInfo member = value.GetType().GetMember(value.ToString()).FirstOrDefault();
            return member?.GetCustomAttribute<DescriptionAttribute>()?.Description ?? value.ToString();
        }

        public static string GetKeyBindCategory(string category)
        {
            if (string.IsNullOrEmpty(category))
                return string.Empty;

            if (CEnvir.Language is ChineseMessages && ChineseKeyBindCategories.TryGetValue(category, out string translated))
                return translated;

            return category;
        }

        public static string FormatKeyCombination(bool ctrl, bool alt, bool shift, Keys key, bool emptyIfNone = false)
        {
            string text = string.Empty;
            if (ctrl)
                text += "Ctrl + ";
            if (alt)
                text += "Alt + ";
            if (shift)
                text += "Shift + ";

            if (emptyIfNone && key == Keys.None)
                return text;

            return text + GetKeyName(key);
        }

        public static string GetKeyName(Keys key)
        {
            bool chinese = CEnvir.Language is ChineseMessages;
            switch (key)
            {
                case Keys.None:
                    return chinese ? "无" : "None";
                case Keys.Back:
                    return chinese ? "退格" : "Backspace";
                case Keys.Space:
                    return chinese ? "空格" : "Space";
                case Keys.Return:
                    return chinese ? "回车" : "Enter";
                case Keys.Escape:
                    return "Esc";
                case Keys.Capital:
                    return chinese ? "大写锁定" : "Cap Lock";
                case Keys.Scroll:
                    return chinese ? "滚动锁定" : "Scroll Lock";
                case Keys.NumLock:
                    return chinese ? "数字锁定" : "Num Lock";
                case Keys.Prior:
                    return chinese ? "上翻页" : "Page Up";
                case Keys.Next:
                    return chinese ? "下翻页" : "Page Down";
                case Keys.Insert:
                    return chinese ? "插入" : "Insert";
                case Keys.Delete:
                    return chinese ? "删除" : "Delete";
                case Keys.Multiply:
                    return chinese ? "小键盘 *" : "Num Pad *";
                case Keys.Add:
                    return chinese ? "小键盘 +" : "Num Pad +";
                case Keys.Subtract:
                    return chinese ? "小键盘 -" : "Num Pad -";
                case Keys.Decimal:
                    return chinese ? "小键盘 ." : "Num Pad .";
                case Keys.Divide:
                    return chinese ? "小键盘 /" : "Num Pad /";
                case Keys.OemSemicolon:
                    return ";";
                case Keys.Oemplus:
                    return "=";
                case Keys.Oemcomma:
                    return ",";
                case Keys.OemMinus:
                    return "-";
                case Keys.OemPeriod:
                    return ".";
                case Keys.OemQuestion:
                    return "/";
                case Keys.Oemtilde:
                    return "'";
                case Keys.OemOpenBrackets:
                    return "[";
                case Keys.OemCloseBrackets:
                    return "]";
                case Keys.OemQuotes:
                    return "#";
                case Keys.Oem8:
                    return "`";
                case Keys.OemBackslash:
                    return "\\";
                case Keys.D1:
                    return "1";
                case Keys.D2:
                    return "2";
                case Keys.D3:
                    return "3";
                case Keys.D4:
                    return "4";
                case Keys.D5:
                    return "5";
                case Keys.D6:
                    return "6";
                case Keys.D7:
                    return "7";
                case Keys.D8:
                    return "8";
                case Keys.D9:
                    return "9";
                case Keys.D0:
                    return "0";
                default:
                    return key.ToString();
            }
        }

        private static string FormatGuildPermission(GuildPermission permission, bool chinese)
        {
            if (permission == GuildPermission.None)
                return chinese ? ChineseGuildPermissions[GuildPermission.None] : GuildPermission.None.ToString();
            if (permission == GuildPermission.Leader)
                return chinese ? ChineseGuildPermissions[GuildPermission.Leader] : GuildPermission.Leader.ToString();

            GuildPermission[] ordered =
            [
                GuildPermission.EditNotice,
                GuildPermission.AddMember,
                GuildPermission.RemoveMember,
                GuildPermission.Storage,
                GuildPermission.FundsRepair,
                GuildPermission.FundsMerchant,
                GuildPermission.FundsMarket,
                GuildPermission.StartWar
            ];

            List<string> labels = new();
            foreach (GuildPermission flag in ordered)
            {
                if ((permission & flag) == flag)
                {
                    labels.Add(chinese && ChineseGuildPermissions.TryGetValue(flag, out string zh)
                        ? zh
                        : GetSingleEnumDescription(flag));
                }
            }

            if (labels.Count > 0)
                return string.Join(chinese ? "、" : ", ", labels);

            return permission.ToString();
        }

        private static string GetSingleEnumDescription(Enum value)
        {
            MemberInfo member = value.GetType().GetMember(value.ToString()).FirstOrDefault();
            return member?.GetCustomAttribute<DescriptionAttribute>()?.Description ?? value.ToString();
        }

        public static string GetBuffTitle(BuffType type)
        {
            if (CEnvir.Language is ChineseMessages && ChineseBuffTitles.TryGetValue(type, out string title))
                return title;

            return type.ToString();
        }

        private static string FormatRequiredClassChinese(RequiredClass requiredClass)
        {
            if (requiredClass == RequiredClass.All) return "全职业";
            if (requiredClass == RequiredClass.None) return "无";

            List<string> names = new List<string>(4);
            if ((requiredClass & RequiredClass.Warrior) == RequiredClass.Warrior)
                names.Add(CEnvir.Language.ClassWarrior);
            if ((requiredClass & RequiredClass.Wizard) == RequiredClass.Wizard)
                names.Add(CEnvir.Language.ClassWizard);
            if ((requiredClass & RequiredClass.Taoist) == RequiredClass.Taoist)
                names.Add(CEnvir.Language.ClassTaoist);
            if ((requiredClass & RequiredClass.Assassin) == RequiredClass.Assassin)
                names.Add(CEnvir.Language.ClassAssassin);

            return names.Count > 0 ? string.Join("、", names) : requiredClass.ToString();
        }
    }
}
