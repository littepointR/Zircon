using MemoryPack;
using System;
using System.Buffers;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using C = Library.Network.ClientPackets;
using G = Library.Network.GeneralPackets;
using S = Library.Network.ServerPackets;

namespace Library.Network
{
    public static class PacketCodec
    {
        public const int HeaderSize = 6;
        public const int DefaultMaxPacketSize = 4 * 1024 * 1024;

        [ThreadStatic]
        private static ArrayBufferWriter<byte> t_payloadWriter;

        public static readonly IReadOnlyDictionary<PacketOpcode, Type> AllOpcodes = new Dictionary<PacketOpcode, Type>
        {
            [PacketOpcode.G_CheckVersion] = typeof(G.CheckVersion),
            [PacketOpcode.G_Connected] = typeof(G.Connected),
            [PacketOpcode.G_Disconnect] = typeof(G.Disconnect),
            [PacketOpcode.G_GoodVersion] = typeof(G.GoodVersion),
            [PacketOpcode.G_Ping] = typeof(G.Ping),
            [PacketOpcode.G_PingResponse] = typeof(G.PingResponse),
            [PacketOpcode.G_Version] = typeof(G.Version),
            [PacketOpcode.C_Activation] = typeof(C.Activation),
            [PacketOpcode.C_ArmourDye] = typeof(C.ArmourDye),
            [PacketOpcode.C_Attack] = typeof(C.Attack),
            [PacketOpcode.C_AutoPathCancel] = typeof(C.AutoPathCancel),
            [PacketOpcode.C_AutoPathMoveStarted] = typeof(C.AutoPathMoveStarted),
            [PacketOpcode.C_AutoPathStart] = typeof(C.AutoPathStart),
            [PacketOpcode.C_AutoPathWaypoint] = typeof(C.AutoPathWaypoint),
            [PacketOpcode.C_AutoPotionLinkChanged] = typeof(C.AutoPotionLinkChanged),
            [PacketOpcode.C_BeltLinkChanged] = typeof(C.BeltLinkChanged),
            [PacketOpcode.C_BlockAdd] = typeof(C.BlockAdd),
            [PacketOpcode.C_BlockRemove] = typeof(C.BlockRemove),
            [PacketOpcode.C_BundleConfirm] = typeof(C.BundleConfirm),
            [PacketOpcode.C_BundleOpen] = typeof(C.BundleOpen),
            [PacketOpcode.C_CaptionChange] = typeof(C.CaptionChange),
            [PacketOpcode.C_ChangeAttackMode] = typeof(C.ChangeAttackMode),
            [PacketOpcode.C_ChangeOnlineState] = typeof(C.ChangeOnlineState),
            [PacketOpcode.C_ChangePassword] = typeof(C.ChangePassword),
            [PacketOpcode.C_ChangePetMode] = typeof(C.ChangePetMode),
            [PacketOpcode.C_Chat] = typeof(C.Chat),
            [PacketOpcode.C_CompanionAdopt] = typeof(C.CompanionAdopt),
            [PacketOpcode.C_CompanionRelease] = typeof(C.CompanionRelease),
            [PacketOpcode.C_CompanionRetrieve] = typeof(C.CompanionRetrieve),
            [PacketOpcode.C_CompanionStore] = typeof(C.CompanionStore),
            [PacketOpcode.C_CompanionUnlock] = typeof(C.CompanionUnlock),
            [PacketOpcode.C_CraftingCancel] = typeof(C.CraftingCancel),
            [PacketOpcode.C_CraftingSetFavourite] = typeof(C.CraftingSetFavourite),
            [PacketOpcode.C_CraftingStart] = typeof(C.CraftingStart),
            [PacketOpcode.C_CurrencyDrop] = typeof(C.CurrencyDrop),
            [PacketOpcode.C_DeleteCharacter] = typeof(C.DeleteCharacter),
            [PacketOpcode.C_FishingCast] = typeof(C.FishingCast),
            [PacketOpcode.C_FortuneCheck] = typeof(C.FortuneCheck),
            [PacketOpcode.C_FriendAdd] = typeof(C.FriendAdd),
            [PacketOpcode.C_FriendRemove] = typeof(C.FriendRemove),
            [PacketOpcode.C_GameGoldRecharge] = typeof(C.GameGoldRecharge),
            [PacketOpcode.C_GameStoreFavouriteToggle] = typeof(C.GameStoreFavouriteToggle),
            [PacketOpcode.C_GameStoreGift] = typeof(C.GameStoreGift),
            [PacketOpcode.C_GenderChange] = typeof(C.GenderChange),
            [PacketOpcode.C_GroupInvite] = typeof(C.GroupInvite),
            [PacketOpcode.C_GroupLFGUpdate] = typeof(C.GroupLFGUpdate),
            [PacketOpcode.C_GroupLootSettings] = typeof(C.GroupLootSettings),
            [PacketOpcode.C_GroupLootShare] = typeof(C.GroupLootShare),
            [PacketOpcode.C_GroupLootTake] = typeof(C.GroupLootTake),
            [PacketOpcode.C_GroupLootVote] = typeof(C.GroupLootVote),
            [PacketOpcode.C_GroupNotify] = typeof(C.GroupNotify),
            [PacketOpcode.C_GroupRemove] = typeof(C.GroupRemove),
            [PacketOpcode.C_GroupRequest] = typeof(C.GroupRequest),
            [PacketOpcode.C_GroupResponse] = typeof(C.GroupResponse),
            [PacketOpcode.C_GroupSwitch] = typeof(C.GroupSwitch),
            [PacketOpcode.C_GuildColour] = typeof(C.GuildColour),
            [PacketOpcode.C_GuildCreate] = typeof(C.GuildCreate),
            [PacketOpcode.C_GuildEditMember] = typeof(C.GuildEditMember),
            [PacketOpcode.C_GuildEditNotice] = typeof(C.GuildEditNotice),
            [PacketOpcode.C_GuildFlag] = typeof(C.GuildFlag),
            [PacketOpcode.C_GuildIncreaseMember] = typeof(C.GuildIncreaseMember),
            [PacketOpcode.C_GuildIncreaseStorage] = typeof(C.GuildIncreaseStorage),
            [PacketOpcode.C_GuildInviteMember] = typeof(C.GuildInviteMember),
            [PacketOpcode.C_GuildKickMember] = typeof(C.GuildKickMember),
            [PacketOpcode.C_GuildRepairCastleGates] = typeof(C.GuildRepairCastleGates),
            [PacketOpcode.C_GuildRepairCastleGuards] = typeof(C.GuildRepairCastleGuards),
            [PacketOpcode.C_GuildRequestConquest] = typeof(C.GuildRequestConquest),
            [PacketOpcode.C_GuildResponse] = typeof(C.GuildResponse),
            [PacketOpcode.C_GuildTax] = typeof(C.GuildTax),
            [PacketOpcode.C_GuildToggleCastleGates] = typeof(C.GuildToggleCastleGates),
            [PacketOpcode.C_GuildWar] = typeof(C.GuildWar),
            [PacketOpcode.C_HairChange] = typeof(C.HairChange),
            [PacketOpcode.C_Harvest] = typeof(C.Harvest),
            [PacketOpcode.C_HelmetToggle] = typeof(C.HelmetToggle),
            [PacketOpcode.C_Hermit] = typeof(C.Hermit),
            [PacketOpcode.C_IncreaseDiscipline] = typeof(C.IncreaseDiscipline),
            [PacketOpcode.C_Inspect] = typeof(C.Inspect),
            [PacketOpcode.C_ItemDelete] = typeof(C.ItemDelete),
            [PacketOpcode.C_ItemDrop] = typeof(C.ItemDrop),
            [PacketOpcode.C_ItemLock] = typeof(C.ItemLock),
            [PacketOpcode.C_ItemMove] = typeof(C.ItemMove),
            [PacketOpcode.C_ItemSort] = typeof(C.ItemSort),
            [PacketOpcode.C_ItemSplit] = typeof(C.ItemSplit),
            [PacketOpcode.C_ItemUse] = typeof(C.ItemUse),
            [PacketOpcode.C_JoinInstance] = typeof(C.JoinInstance),
            [PacketOpcode.C_JoinStarterGuild] = typeof(C.JoinStarterGuild),
            [PacketOpcode.C_Login] = typeof(C.Login),
            [PacketOpcode.C_Logout] = typeof(C.Logout),
            [PacketOpcode.C_LootBoxConfirmSelection] = typeof(C.LootBoxConfirmSelection),
            [PacketOpcode.C_LootBoxOpen] = typeof(C.LootBoxOpen),
            [PacketOpcode.C_LootBoxReroll] = typeof(C.LootBoxReroll),
            [PacketOpcode.C_LootBoxReveal] = typeof(C.LootBoxReveal),
            [PacketOpcode.C_LootBoxTakeItems] = typeof(C.LootBoxTakeItems),
            [PacketOpcode.C_Magic] = typeof(C.Magic),
            [PacketOpcode.C_MagicKey] = typeof(C.MagicKey),
            [PacketOpcode.C_MagicToggle] = typeof(C.MagicToggle),
            [PacketOpcode.C_MailDelete] = typeof(C.MailDelete),
            [PacketOpcode.C_MailGetItem] = typeof(C.MailGetItem),
            [PacketOpcode.C_MailOpened] = typeof(C.MailOpened),
            [PacketOpcode.C_MailSend] = typeof(C.MailSend),
            [PacketOpcode.C_MarketPlaceBuy] = typeof(C.MarketPlaceBuy),
            [PacketOpcode.C_MarketPlaceCancelConsign] = typeof(C.MarketPlaceCancelConsign),
            [PacketOpcode.C_MarketPlaceConsign] = typeof(C.MarketPlaceConsign),
            [PacketOpcode.C_MarketPlaceHistory] = typeof(C.MarketPlaceHistory),
            [PacketOpcode.C_MarketPlaceSearch] = typeof(C.MarketPlaceSearch),
            [PacketOpcode.C_MarketPlaceSearchIndex] = typeof(C.MarketPlaceSearchIndex),
            [PacketOpcode.C_MarketPlaceStoreBuy] = typeof(C.MarketPlaceStoreBuy),
            [PacketOpcode.C_MarriageMakeRing] = typeof(C.MarriageMakeRing),
            [PacketOpcode.C_MarriageResponse] = typeof(C.MarriageResponse),
            [PacketOpcode.C_MarriageTeleport] = typeof(C.MarriageTeleport),
            [PacketOpcode.C_MilestoneActive] = typeof(C.MilestoneActive),
            [PacketOpcode.C_MilestoneClaim] = typeof(C.MilestoneClaim),
            [PacketOpcode.C_MilestoneNotify] = typeof(C.MilestoneNotify),
            [PacketOpcode.C_Mining] = typeof(C.Mining),
            [PacketOpcode.C_Mount] = typeof(C.Mount),
            [PacketOpcode.C_Move] = typeof(C.Move),
            [PacketOpcode.C_NPCAccessoryLevelUp] = typeof(C.NPCAccessoryLevelUp),
            [PacketOpcode.C_NPCAccessoryRefine] = typeof(C.NPCAccessoryRefine),
            [PacketOpcode.C_NPCAccessoryReset] = typeof(C.NPCAccessoryReset),
            [PacketOpcode.C_NPCAccessoryUpgrade] = typeof(C.NPCAccessoryUpgrade),
            [PacketOpcode.C_NPCButton] = typeof(C.NPCButton),
            [PacketOpcode.C_NPCBuy] = typeof(C.NPCBuy),
            [PacketOpcode.C_NPCCall] = typeof(C.NPCCall),
            [PacketOpcode.C_NPCClose] = typeof(C.NPCClose),
            [PacketOpcode.C_NPCFragment] = typeof(C.NPCFragment),
            [PacketOpcode.C_NPCMasterRefine] = typeof(C.NPCMasterRefine),
            [PacketOpcode.C_NPCMasterRefineEvaluate] = typeof(C.NPCMasterRefineEvaluate),
            [PacketOpcode.C_NPCRefine] = typeof(C.NPCRefine),
            [PacketOpcode.C_NPCRefineRetrieve] = typeof(C.NPCRefineRetrieve),
            [PacketOpcode.C_NPCRefinementStone] = typeof(C.NPCRefinementStone),
            [PacketOpcode.C_NPCRepair] = typeof(C.NPCRepair),
            [PacketOpcode.C_NPCRoll] = typeof(C.NPCRoll),
            [PacketOpcode.C_NPCRollResult] = typeof(C.NPCRollResult),
            [PacketOpcode.C_NPCSell] = typeof(C.NPCSell),
            [PacketOpcode.C_NPCSocketCombine] = typeof(C.NPCSocketCombine),
            [PacketOpcode.C_NPCSocketItem] = typeof(C.NPCSocketItem),
            [PacketOpcode.C_NPCWeaponCraft] = typeof(C.NPCWeaponCraft),
            [PacketOpcode.C_NameChange] = typeof(C.NameChange),
            [PacketOpcode.C_NewAccount] = typeof(C.NewAccount),
            [PacketOpcode.C_NewCharacter] = typeof(C.NewCharacter),
            [PacketOpcode.C_ObservableSwitch] = typeof(C.ObservableSwitch),
            [PacketOpcode.C_ObserverRequest] = typeof(C.ObserverRequest),
            [PacketOpcode.C_PickUp] = typeof(C.PickUp),
            [PacketOpcode.C_QuestAbandon] = typeof(C.QuestAbandon),
            [PacketOpcode.C_QuestAccept] = typeof(C.QuestAccept),
            [PacketOpcode.C_QuestComplete] = typeof(C.QuestComplete),
            [PacketOpcode.C_QuestTrack] = typeof(C.QuestTrack),
            [PacketOpcode.C_RangeAttack] = typeof(C.RangeAttack),
            [PacketOpcode.C_RankRequest] = typeof(C.RankRequest),
            [PacketOpcode.C_RankSearch] = typeof(C.RankSearch),
            [PacketOpcode.C_RequestActivationKey] = typeof(C.RequestActivationKey),
            [PacketOpcode.C_RequestPasswordReset] = typeof(C.RequestPasswordReset),
            [PacketOpcode.C_ResetPassword] = typeof(C.ResetPassword),
            [PacketOpcode.C_SelectLanguage] = typeof(C.SelectLanguage),
            [PacketOpcode.C_SendCompanionFilters] = typeof(C.SendCompanionFilters),
            [PacketOpcode.C_StartGame] = typeof(C.StartGame),
            [PacketOpcode.C_Taming] = typeof(C.Taming),
            [PacketOpcode.C_TamingSuccess] = typeof(C.TamingSuccess),
            [PacketOpcode.C_TeleportRing] = typeof(C.TeleportRing),
            [PacketOpcode.C_TownRevive] = typeof(C.TownRevive),
            [PacketOpcode.C_TradeAddGold] = typeof(C.TradeAddGold),
            [PacketOpcode.C_TradeAddItem] = typeof(C.TradeAddItem),
            [PacketOpcode.C_TradeClose] = typeof(C.TradeClose),
            [PacketOpcode.C_TradeConfirm] = typeof(C.TradeConfirm),
            [PacketOpcode.C_TradeRequest] = typeof(C.TradeRequest),
            [PacketOpcode.C_TradeRequestResponse] = typeof(C.TradeRequestResponse),
            [PacketOpcode.C_Turn] = typeof(C.Turn),
            [PacketOpcode.S_Activation] = typeof(S.Activation),
            [PacketOpcode.S_AutoPathChanged] = typeof(S.AutoPathChanged),
            [PacketOpcode.S_BlockAdd] = typeof(S.BlockAdd),
            [PacketOpcode.S_BlockRemove] = typeof(S.BlockRemove),
            [PacketOpcode.S_BuffAdd] = typeof(S.BuffAdd),
            [PacketOpcode.S_BuffChanged] = typeof(S.BuffChanged),
            [PacketOpcode.S_BuffPaused] = typeof(S.BuffPaused),
            [PacketOpcode.S_BuffRemove] = typeof(S.BuffRemove),
            [PacketOpcode.S_BuffTime] = typeof(S.BuffTime),
            [PacketOpcode.S_BundleClose] = typeof(S.BundleClose),
            [PacketOpcode.S_BundleOpen] = typeof(S.BundleOpen),
            [PacketOpcode.S_ChangeAttackMode] = typeof(S.ChangeAttackMode),
            [PacketOpcode.S_ChangePassword] = typeof(S.ChangePassword),
            [PacketOpcode.S_ChangePetMode] = typeof(S.ChangePetMode),
            [PacketOpcode.S_Chat] = typeof(S.Chat),
            [PacketOpcode.S_CombatTime] = typeof(S.CombatTime),
            [PacketOpcode.S_CompanionAdopt] = typeof(S.CompanionAdopt),
            [PacketOpcode.S_CompanionItemsGained] = typeof(S.CompanionItemsGained),
            [PacketOpcode.S_CompanionRelease] = typeof(S.CompanionRelease),
            [PacketOpcode.S_CompanionRetrieve] = typeof(S.CompanionRetrieve),
            [PacketOpcode.S_CompanionShapeUpdate] = typeof(S.CompanionShapeUpdate),
            [PacketOpcode.S_CompanionSkillUpdate] = typeof(S.CompanionSkillUpdate),
            [PacketOpcode.S_CompanionStore] = typeof(S.CompanionStore),
            [PacketOpcode.S_CompanionUnlock] = typeof(S.CompanionUnlock),
            [PacketOpcode.S_CompanionUpdate] = typeof(S.CompanionUpdate),
            [PacketOpcode.S_CompanionWeightUpdate] = typeof(S.CompanionWeightUpdate),
            [PacketOpcode.S_CraftingEnded] = typeof(S.CraftingEnded),
            [PacketOpcode.S_CraftingStarted] = typeof(S.CraftingStarted),
            [PacketOpcode.S_CraftingState] = typeof(S.CraftingState),
            [PacketOpcode.S_CurrencyChanged] = typeof(S.CurrencyChanged),
            [PacketOpcode.S_DataObjectHealthMana] = typeof(S.DataObjectHealthMana),
            [PacketOpcode.S_DataObjectItem] = typeof(S.DataObjectItem),
            [PacketOpcode.S_DataObjectLocation] = typeof(S.DataObjectLocation),
            [PacketOpcode.S_DataObjectMaxHealthMana] = typeof(S.DataObjectMaxHealthMana),
            [PacketOpcode.S_DataObjectMonster] = typeof(S.DataObjectMonster),
            [PacketOpcode.S_DataObjectPlayer] = typeof(S.DataObjectPlayer),
            [PacketOpcode.S_DataObjectRemove] = typeof(S.DataObjectRemove),
            [PacketOpcode.S_DayChanged] = typeof(S.DayChanged),
            [PacketOpcode.S_DeleteCharacter] = typeof(S.DeleteCharacter),
            [PacketOpcode.S_DisciplineExperienceChanged] = typeof(S.DisciplineExperienceChanged),
            [PacketOpcode.S_DisciplineUpdate] = typeof(S.DisciplineUpdate),
            [PacketOpcode.S_FishingStats] = typeof(S.FishingStats),
            [PacketOpcode.S_FocusChanged] = typeof(S.FocusChanged),
            [PacketOpcode.S_FortuneUpdate] = typeof(S.FortuneUpdate),
            [PacketOpcode.S_FriendAdd] = typeof(S.FriendAdd),
            [PacketOpcode.S_FriendRemove] = typeof(S.FriendRemove),
            [PacketOpcode.S_FriendUpdate] = typeof(S.FriendUpdate),
            [PacketOpcode.S_GainedExperience] = typeof(S.GainedExperience),
            [PacketOpcode.S_GameLogout] = typeof(S.GameLogout),
            [PacketOpcode.S_GameStoreData] = typeof(S.GameStoreData),
            [PacketOpcode.S_GameStoreFavouriteChanged] = typeof(S.GameStoreFavouriteChanged),
            [PacketOpcode.S_GameStoreGift] = typeof(S.GameStoreGift),
            [PacketOpcode.S_GameStoreTopItems] = typeof(S.GameStoreTopItems),
            [PacketOpcode.S_GroupInvite] = typeof(S.GroupInvite),
            [PacketOpcode.S_GroupLFG] = typeof(S.GroupLFG),
            [PacketOpcode.S_GroupLootResult] = typeof(S.GroupLootResult),
            [PacketOpcode.S_GroupLootUpdate] = typeof(S.GroupLootUpdate),
            [PacketOpcode.S_GroupLootVotePrompt] = typeof(S.GroupLootVotePrompt),
            [PacketOpcode.S_GroupMember] = typeof(S.GroupMember),
            [PacketOpcode.S_GroupRemove] = typeof(S.GroupRemove),
            [PacketOpcode.S_GroupRequest] = typeof(S.GroupRequest),
            [PacketOpcode.S_GroupSwitch] = typeof(S.GroupSwitch),
            [PacketOpcode.S_GroupUpdate] = typeof(S.GroupUpdate),
            [PacketOpcode.S_GuildCastleInfo] = typeof(S.GuildCastleInfo),
            [PacketOpcode.S_GuildChanged] = typeof(S.GuildChanged),
            [PacketOpcode.S_GuildConquestDate] = typeof(S.GuildConquestDate),
            [PacketOpcode.S_GuildConquestFinished] = typeof(S.GuildConquestFinished),
            [PacketOpcode.S_GuildConquestStarted] = typeof(S.GuildConquestStarted),
            [PacketOpcode.S_GuildCreate] = typeof(S.GuildCreate),
            [PacketOpcode.S_GuildDayReset] = typeof(S.GuildDayReset),
            [PacketOpcode.S_GuildFundsChanged] = typeof(S.GuildFundsChanged),
            [PacketOpcode.S_GuildGetItem] = typeof(S.GuildGetItem),
            [PacketOpcode.S_GuildIncreaseMember] = typeof(S.GuildIncreaseMember),
            [PacketOpcode.S_GuildIncreaseStorage] = typeof(S.GuildIncreaseStorage),
            [PacketOpcode.S_GuildInfo] = typeof(S.GuildInfo),
            [PacketOpcode.S_GuildInvite] = typeof(S.GuildInvite),
            [PacketOpcode.S_GuildInviteMember] = typeof(S.GuildInviteMember),
            [PacketOpcode.S_GuildKick] = typeof(S.GuildKick),
            [PacketOpcode.S_GuildMemberContribution] = typeof(S.GuildMemberContribution),
            [PacketOpcode.S_GuildMemberOffline] = typeof(S.GuildMemberOffline),
            [PacketOpcode.S_GuildMemberOnline] = typeof(S.GuildMemberOnline),
            [PacketOpcode.S_GuildNewItem] = typeof(S.GuildNewItem),
            [PacketOpcode.S_GuildNoticeChanged] = typeof(S.GuildNoticeChanged),
            [PacketOpcode.S_GuildStats] = typeof(S.GuildStats),
            [PacketOpcode.S_GuildTax] = typeof(S.GuildTax),
            [PacketOpcode.S_GuildUpdate] = typeof(S.GuildUpdate),
            [PacketOpcode.S_GuildWar] = typeof(S.GuildWar),
            [PacketOpcode.S_GuildWarFinished] = typeof(S.GuildWarFinished),
            [PacketOpcode.S_GuildWarStarted] = typeof(S.GuildWarStarted),
            [PacketOpcode.S_HealthChanged] = typeof(S.HealthChanged),
            [PacketOpcode.S_HelmetToggle] = typeof(S.HelmetToggle),
            [PacketOpcode.S_InformMaxExperience] = typeof(S.InformMaxExperience),
            [PacketOpcode.S_Inspect] = typeof(S.Inspect),
            [PacketOpcode.S_ItemAcessoryRefined] = typeof(S.ItemAcessoryRefined),
            [PacketOpcode.S_ItemChanged] = typeof(S.ItemChanged),
            [PacketOpcode.S_ItemDelete] = typeof(S.ItemDelete),
            [PacketOpcode.S_ItemDurability] = typeof(S.ItemDurability),
            [PacketOpcode.S_ItemExperience] = typeof(S.ItemExperience),
            [PacketOpcode.S_ItemLock] = typeof(S.ItemLock),
            [PacketOpcode.S_ItemMove] = typeof(S.ItemMove),
            [PacketOpcode.S_ItemSort] = typeof(S.ItemSort),
            [PacketOpcode.S_ItemSplit] = typeof(S.ItemSplit),
            [PacketOpcode.S_ItemStatsChanged] = typeof(S.ItemStatsChanged),
            [PacketOpcode.S_ItemStatsRefreshed] = typeof(S.ItemStatsRefreshed),
            [PacketOpcode.S_ItemUseDelay] = typeof(S.ItemUseDelay),
            [PacketOpcode.S_ItemsChanged] = typeof(S.ItemsChanged),
            [PacketOpcode.S_ItemsGained] = typeof(S.ItemsGained),
            [PacketOpcode.S_JoinInstance] = typeof(S.JoinInstance),
            [PacketOpcode.S_LevelChanged] = typeof(S.LevelChanged),
            [PacketOpcode.S_Login] = typeof(S.Login),
            [PacketOpcode.S_LootBoxClose] = typeof(S.LootBoxClose),
            [PacketOpcode.S_LootBoxOpen] = typeof(S.LootBoxOpen),
            [PacketOpcode.S_MagicCooldown] = typeof(S.MagicCooldown),
            [PacketOpcode.S_MagicLeveled] = typeof(S.MagicLeveled),
            [PacketOpcode.S_MagicToggle] = typeof(S.MagicToggle),
            [PacketOpcode.S_MailDelete] = typeof(S.MailDelete),
            [PacketOpcode.S_MailItemDelete] = typeof(S.MailItemDelete),
            [PacketOpcode.S_MailList] = typeof(S.MailList),
            [PacketOpcode.S_MailNew] = typeof(S.MailNew),
            [PacketOpcode.S_MailSend] = typeof(S.MailSend),
            [PacketOpcode.S_ManaChanged] = typeof(S.ManaChanged),
            [PacketOpcode.S_MapChanged] = typeof(S.MapChanged),
            [PacketOpcode.S_MapEffect] = typeof(S.MapEffect),
            [PacketOpcode.S_MarketPlaceBuy] = typeof(S.MarketPlaceBuy),
            [PacketOpcode.S_MarketPlaceConsign] = typeof(S.MarketPlaceConsign),
            [PacketOpcode.S_MarketPlaceConsignChanged] = typeof(S.MarketPlaceConsignChanged),
            [PacketOpcode.S_MarketPlaceHistory] = typeof(S.MarketPlaceHistory),
            [PacketOpcode.S_MarketPlaceSearch] = typeof(S.MarketPlaceSearch),
            [PacketOpcode.S_MarketPlaceSearchCount] = typeof(S.MarketPlaceSearchCount),
            [PacketOpcode.S_MarketPlaceSearchIndex] = typeof(S.MarketPlaceSearchIndex),
            [PacketOpcode.S_MarketPlaceStoreBuy] = typeof(S.MarketPlaceStoreBuy),
            [PacketOpcode.S_MarriageInfo] = typeof(S.MarriageInfo),
            [PacketOpcode.S_MarriageInvite] = typeof(S.MarriageInvite),
            [PacketOpcode.S_MarriageMakeRing] = typeof(S.MarriageMakeRing),
            [PacketOpcode.S_MarriageOnlineChanged] = typeof(S.MarriageOnlineChanged),
            [PacketOpcode.S_MarriageRemoveRing] = typeof(S.MarriageRemoveRing),
            [PacketOpcode.S_MilestoneEarned] = typeof(S.MilestoneEarned),
            [PacketOpcode.S_MountFailed] = typeof(S.MountFailed),
            [PacketOpcode.S_NPCAccessoryLevelUp] = typeof(S.NPCAccessoryLevelUp),
            [PacketOpcode.S_NPCAccessoryRefine] = typeof(S.NPCAccessoryRefine),
            [PacketOpcode.S_NPCAccessoryUpgrade] = typeof(S.NPCAccessoryUpgrade),
            [PacketOpcode.S_NPCClose] = typeof(S.NPCClose),
            [PacketOpcode.S_NPCMasterRefine] = typeof(S.NPCMasterRefine),
            [PacketOpcode.S_NPCRefine] = typeof(S.NPCRefine),
            [PacketOpcode.S_NPCRefineRetrieve] = typeof(S.NPCRefineRetrieve),
            [PacketOpcode.S_NPCRefinementStone] = typeof(S.NPCRefinementStone),
            [PacketOpcode.S_NPCRepair] = typeof(S.NPCRepair),
            [PacketOpcode.S_NPCResponse] = typeof(S.NPCResponse),
            [PacketOpcode.S_NPCRoll] = typeof(S.NPCRoll),
            [PacketOpcode.S_NPCSocketCombine] = typeof(S.NPCSocketCombine),
            [PacketOpcode.S_NPCSocketItem] = typeof(S.NPCSocketItem),
            [PacketOpcode.S_NPCWeaponCraft] = typeof(S.NPCWeaponCraft),
            [PacketOpcode.S_NewAccount] = typeof(S.NewAccount),
            [PacketOpcode.S_NewCharacter] = typeof(S.NewCharacter),
            [PacketOpcode.S_NewMagic] = typeof(S.NewMagic),
            [PacketOpcode.S_ObjectAttack] = typeof(S.ObjectAttack),
            [PacketOpcode.S_ObjectBuffAdd] = typeof(S.ObjectBuffAdd),
            [PacketOpcode.S_ObjectBuffRemove] = typeof(S.ObjectBuffRemove),
            [PacketOpcode.S_ObjectDash] = typeof(S.ObjectDash),
            [PacketOpcode.S_ObjectDied] = typeof(S.ObjectDied),
            [PacketOpcode.S_ObjectEffect] = typeof(S.ObjectEffect),
            [PacketOpcode.S_ObjectFishing] = typeof(S.ObjectFishing),
            [PacketOpcode.S_ObjectHarvest] = typeof(S.ObjectHarvest),
            [PacketOpcode.S_ObjectHarvested] = typeof(S.ObjectHarvested),
            [PacketOpcode.S_ObjectHide] = typeof(S.ObjectHide),
            [PacketOpcode.S_ObjectIdle] = typeof(S.ObjectIdle),
            [PacketOpcode.S_ObjectItem] = typeof(S.ObjectItem),
            [PacketOpcode.S_ObjectLeveled] = typeof(S.ObjectLeveled),
            [PacketOpcode.S_ObjectMagic] = typeof(S.ObjectMagic),
            [PacketOpcode.S_ObjectMining] = typeof(S.ObjectMining),
            [PacketOpcode.S_ObjectMonster] = typeof(S.ObjectMonster),
            [PacketOpcode.S_ObjectMount] = typeof(S.ObjectMount),
            [PacketOpcode.S_ObjectMove] = typeof(S.ObjectMove),
            [PacketOpcode.S_ObjectNPC] = typeof(S.ObjectNPC),
            [PacketOpcode.S_ObjectNameColour] = typeof(S.ObjectNameColour),
            [PacketOpcode.S_ObjectPetOwnerChanged] = typeof(S.ObjectPetOwnerChanged),
            [PacketOpcode.S_ObjectPlayer] = typeof(S.ObjectPlayer),
            [PacketOpcode.S_ObjectPoison] = typeof(S.ObjectPoison),
            [PacketOpcode.S_ObjectProjectile] = typeof(S.ObjectProjectile),
            [PacketOpcode.S_ObjectPushed] = typeof(S.ObjectPushed),
            [PacketOpcode.S_ObjectRangeAttack] = typeof(S.ObjectRangeAttack),
            [PacketOpcode.S_ObjectRemove] = typeof(S.ObjectRemove),
            [PacketOpcode.S_ObjectRevive] = typeof(S.ObjectRevive),
            [PacketOpcode.S_ObjectShow] = typeof(S.ObjectShow),
            [PacketOpcode.S_ObjectSpell] = typeof(S.ObjectSpell),
            [PacketOpcode.S_ObjectSpellChanged] = typeof(S.ObjectSpellChanged),
            [PacketOpcode.S_ObjectStats] = typeof(S.ObjectStats),
            [PacketOpcode.S_ObjectStruck] = typeof(S.ObjectStruck),
            [PacketOpcode.S_ObjectTaming] = typeof(S.ObjectTaming),
            [PacketOpcode.S_ObjectTurn] = typeof(S.ObjectTurn),
            [PacketOpcode.S_ObservableSwitch] = typeof(S.ObservableSwitch),
            [PacketOpcode.S_PlayerChangeUpdate] = typeof(S.PlayerChangeUpdate),
            [PacketOpcode.S_PlayerUpdate] = typeof(S.PlayerUpdate),
            [PacketOpcode.S_QuestCancelled] = typeof(S.QuestCancelled),
            [PacketOpcode.S_QuestChanged] = typeof(S.QuestChanged),
            [PacketOpcode.S_RankSearch] = typeof(S.RankSearch),
            [PacketOpcode.S_Rankings] = typeof(S.Rankings),
            [PacketOpcode.S_RefineList] = typeof(S.RefineList),
            [PacketOpcode.S_RequestActivationKey] = typeof(S.RequestActivationKey),
            [PacketOpcode.S_RequestPasswordReset] = typeof(S.RequestPasswordReset),
            [PacketOpcode.S_ResetPassword] = typeof(S.ResetPassword),
            [PacketOpcode.S_ReviveTimers] = typeof(S.ReviveTimers),
            [PacketOpcode.S_SafeZoneChanged] = typeof(S.SafeZoneChanged),
            [PacketOpcode.S_SelectLogout] = typeof(S.SelectLogout),
            [PacketOpcode.S_SendCompanionFilters] = typeof(S.SendCompanionFilters),
            [PacketOpcode.S_SetTimer] = typeof(S.SetTimer),
            [PacketOpcode.S_StartGame] = typeof(S.StartGame),
            [PacketOpcode.S_StartObserver] = typeof(S.StartObserver),
            [PacketOpcode.S_StatsUpdate] = typeof(S.StatsUpdate),
            [PacketOpcode.S_StorageSize] = typeof(S.StorageSize),
            [PacketOpcode.S_TimeOfDayChanged] = typeof(S.TimeOfDayChanged),
            [PacketOpcode.S_TradeAddGold] = typeof(S.TradeAddGold),
            [PacketOpcode.S_TradeAddItem] = typeof(S.TradeAddItem),
            [PacketOpcode.S_TradeClose] = typeof(S.TradeClose),
            [PacketOpcode.S_TradeGoldAdded] = typeof(S.TradeGoldAdded),
            [PacketOpcode.S_TradeItemAdded] = typeof(S.TradeItemAdded),
            [PacketOpcode.S_TradeOpen] = typeof(S.TradeOpen),
            [PacketOpcode.S_TradeRequest] = typeof(S.TradeRequest),
            [PacketOpcode.S_TradeUnlock] = typeof(S.TradeUnlock),
            [PacketOpcode.S_UserLocation] = typeof(S.UserLocation),
            [PacketOpcode.S_UserMilestones] = typeof(S.UserMilestones),
            [PacketOpcode.S_WeightUpdate] = typeof(S.WeightUpdate),
        };

        static PacketCodec()
        {
            MemoryPackFormatters.EnsureRegistered();
        }

        public static bool IsValidOpcode(PacketOpcode opcode) => opcode switch
        {
            >= PacketOpcode.G_CheckVersion and <= PacketOpcode.G_Version => true,
            >= PacketOpcode.C_Activation and <= PacketOpcode.C_Turn => true,
            >= PacketOpcode.S_Activation and <= PacketOpcode.S_WeightUpdate => true,
            _ => false,
        };

        public static int WriteFrame(IBufferWriter<byte> output, Packet packet)
        {
            if (output == null) throw new ArgumentNullException(nameof(output));
            if (packet == null) throw new ArgumentNullException(nameof(packet));

            MemoryPackFormatters.EnsureRegistered();
            ArrayBufferWriter<byte> payloadWriter = t_payloadWriter ??= new ArrayBufferWriter<byte>(512);
            payloadWriter.Clear();

            SerializePayload(payloadWriter, packet);

            int payloadLength = payloadWriter.WrittenCount;
            int frameLength = HeaderSize + payloadLength;
            packet.Length = frameLength;

            Span<byte> header = output.GetSpan(HeaderSize);
            BinaryPrimitives.WriteInt32LittleEndian(header, frameLength);
            BinaryPrimitives.WriteUInt16LittleEndian(header.Slice(4), (ushort)packet.Opcode);
            output.Advance(HeaderSize);

            if (payloadLength > 0)
            {
                Span<byte> body = output.GetSpan(payloadLength);
                payloadWriter.WrittenSpan.CopyTo(body);
                output.Advance(payloadLength);
            }

            return frameLength;
        }

        public static byte[] SerializeFrameToArray(Packet packet)
        {
            ArrayBufferWriter<byte> writer = new ArrayBufferWriter<byte>(512);
            WriteFrame(writer, packet);
            return writer.WrittenSpan.ToArray();
        }

        public static Packet ReceivePacketLegacy(byte[] rawBytes, out byte[] extra)
        {
            extra = rawBytes;
            if (rawBytes == null || rawBytes.Length < 4)
                return null;

            ReadOnlySequence<byte> sequence = new ReadOnlySequence<byte>(rawBytes);
            if (!TryReadFrame(ref sequence, DefaultMaxPacketSize, out Packet packet, out int frameLength))
                return null;

            extra = sequence.Length == 0 ? Array.Empty<byte>() : sequence.ToArray();
            return packet;
        }

        public static bool TryReadFrame(ref ReadOnlySequence<byte> buffer, int maxPacketSize, out Packet packet, out int frameLength)
        {
            packet = null;
            frameLength = 0;

            if (buffer.Length < 4)
                return false;

            Span<byte> lenBytes = stackalloc byte[4];
            buffer.Slice(0, 4).CopyTo(lenBytes);
            frameLength = BinaryPrimitives.ReadInt32LittleEndian(lenBytes);

            if (frameLength < HeaderSize || frameLength > maxPacketSize)
                throw new InvalidDataException($"Invalid packet frame length {frameLength} (allowed {HeaderSize}..{maxPacketSize}).");

            if (buffer.Length < frameLength)
                return false;

            Span<byte> opBytes = stackalloc byte[2];
            buffer.Slice(4, 2).CopyTo(opBytes);
            PacketOpcode opcode = (PacketOpcode)BinaryPrimitives.ReadUInt16LittleEndian(opBytes);

            if (!IsValidOpcode(opcode))
                throw new InvalidDataException($"Unknown packet opcode {(ushort)opcode}.");

            MemoryPackFormatters.EnsureRegistered();
            ReadOnlySequence<byte> payload = buffer.Slice(HeaderSize, frameLength - HeaderSize);
            packet = DeserializePayload(opcode, payload);
            packet.Length = frameLength;

            buffer = buffer.Slice(frameLength);
            return true;
        }

        private static void SerializePayload(IBufferWriter<byte> writer, Packet packet)
        {
            switch (packet.Opcode)
            {
                case PacketOpcode.G_CheckVersion: MemoryPackSerializer.Serialize(writer, (G.CheckVersion)packet); break;
                case PacketOpcode.G_Connected: MemoryPackSerializer.Serialize(writer, (G.Connected)packet); break;
                case PacketOpcode.G_Disconnect: MemoryPackSerializer.Serialize(writer, (G.Disconnect)packet); break;
                case PacketOpcode.G_GoodVersion: MemoryPackSerializer.Serialize(writer, (G.GoodVersion)packet); break;
                case PacketOpcode.G_Ping: MemoryPackSerializer.Serialize(writer, (G.Ping)packet); break;
                case PacketOpcode.G_PingResponse: MemoryPackSerializer.Serialize(writer, (G.PingResponse)packet); break;
                case PacketOpcode.G_Version: MemoryPackSerializer.Serialize(writer, (G.Version)packet); break;
                case PacketOpcode.C_Activation: MemoryPackSerializer.Serialize(writer, (C.Activation)packet); break;
                case PacketOpcode.C_ArmourDye: MemoryPackSerializer.Serialize(writer, (C.ArmourDye)packet); break;
                case PacketOpcode.C_Attack: MemoryPackSerializer.Serialize(writer, (C.Attack)packet); break;
                case PacketOpcode.C_AutoPathCancel: MemoryPackSerializer.Serialize(writer, (C.AutoPathCancel)packet); break;
                case PacketOpcode.C_AutoPathMoveStarted: MemoryPackSerializer.Serialize(writer, (C.AutoPathMoveStarted)packet); break;
                case PacketOpcode.C_AutoPathStart: MemoryPackSerializer.Serialize(writer, (C.AutoPathStart)packet); break;
                case PacketOpcode.C_AutoPathWaypoint: MemoryPackSerializer.Serialize(writer, (C.AutoPathWaypoint)packet); break;
                case PacketOpcode.C_AutoPotionLinkChanged: MemoryPackSerializer.Serialize(writer, (C.AutoPotionLinkChanged)packet); break;
                case PacketOpcode.C_BeltLinkChanged: MemoryPackSerializer.Serialize(writer, (C.BeltLinkChanged)packet); break;
                case PacketOpcode.C_BlockAdd: MemoryPackSerializer.Serialize(writer, (C.BlockAdd)packet); break;
                case PacketOpcode.C_BlockRemove: MemoryPackSerializer.Serialize(writer, (C.BlockRemove)packet); break;
                case PacketOpcode.C_BundleConfirm: MemoryPackSerializer.Serialize(writer, (C.BundleConfirm)packet); break;
                case PacketOpcode.C_BundleOpen: MemoryPackSerializer.Serialize(writer, (C.BundleOpen)packet); break;
                case PacketOpcode.C_CaptionChange: MemoryPackSerializer.Serialize(writer, (C.CaptionChange)packet); break;
                case PacketOpcode.C_ChangeAttackMode: MemoryPackSerializer.Serialize(writer, (C.ChangeAttackMode)packet); break;
                case PacketOpcode.C_ChangeOnlineState: MemoryPackSerializer.Serialize(writer, (C.ChangeOnlineState)packet); break;
                case PacketOpcode.C_ChangePassword: MemoryPackSerializer.Serialize(writer, (C.ChangePassword)packet); break;
                case PacketOpcode.C_ChangePetMode: MemoryPackSerializer.Serialize(writer, (C.ChangePetMode)packet); break;
                case PacketOpcode.C_Chat: MemoryPackSerializer.Serialize(writer, (C.Chat)packet); break;
                case PacketOpcode.C_CompanionAdopt: MemoryPackSerializer.Serialize(writer, (C.CompanionAdopt)packet); break;
                case PacketOpcode.C_CompanionRelease: MemoryPackSerializer.Serialize(writer, (C.CompanionRelease)packet); break;
                case PacketOpcode.C_CompanionRetrieve: MemoryPackSerializer.Serialize(writer, (C.CompanionRetrieve)packet); break;
                case PacketOpcode.C_CompanionStore: MemoryPackSerializer.Serialize(writer, (C.CompanionStore)packet); break;
                case PacketOpcode.C_CompanionUnlock: MemoryPackSerializer.Serialize(writer, (C.CompanionUnlock)packet); break;
                case PacketOpcode.C_CraftingCancel: MemoryPackSerializer.Serialize(writer, (C.CraftingCancel)packet); break;
                case PacketOpcode.C_CraftingSetFavourite: MemoryPackSerializer.Serialize(writer, (C.CraftingSetFavourite)packet); break;
                case PacketOpcode.C_CraftingStart: MemoryPackSerializer.Serialize(writer, (C.CraftingStart)packet); break;
                case PacketOpcode.C_CurrencyDrop: MemoryPackSerializer.Serialize(writer, (C.CurrencyDrop)packet); break;
                case PacketOpcode.C_DeleteCharacter: MemoryPackSerializer.Serialize(writer, (C.DeleteCharacter)packet); break;
                case PacketOpcode.C_FishingCast: MemoryPackSerializer.Serialize(writer, (C.FishingCast)packet); break;
                case PacketOpcode.C_FortuneCheck: MemoryPackSerializer.Serialize(writer, (C.FortuneCheck)packet); break;
                case PacketOpcode.C_FriendAdd: MemoryPackSerializer.Serialize(writer, (C.FriendAdd)packet); break;
                case PacketOpcode.C_FriendRemove: MemoryPackSerializer.Serialize(writer, (C.FriendRemove)packet); break;
                case PacketOpcode.C_GameGoldRecharge: MemoryPackSerializer.Serialize(writer, (C.GameGoldRecharge)packet); break;
                case PacketOpcode.C_GameStoreFavouriteToggle: MemoryPackSerializer.Serialize(writer, (C.GameStoreFavouriteToggle)packet); break;
                case PacketOpcode.C_GameStoreGift: MemoryPackSerializer.Serialize(writer, (C.GameStoreGift)packet); break;
                case PacketOpcode.C_GenderChange: MemoryPackSerializer.Serialize(writer, (C.GenderChange)packet); break;
                case PacketOpcode.C_GroupInvite: MemoryPackSerializer.Serialize(writer, (C.GroupInvite)packet); break;
                case PacketOpcode.C_GroupLFGUpdate: MemoryPackSerializer.Serialize(writer, (C.GroupLFGUpdate)packet); break;
                case PacketOpcode.C_GroupLootSettings: MemoryPackSerializer.Serialize(writer, (C.GroupLootSettings)packet); break;
                case PacketOpcode.C_GroupLootShare: MemoryPackSerializer.Serialize(writer, (C.GroupLootShare)packet); break;
                case PacketOpcode.C_GroupLootTake: MemoryPackSerializer.Serialize(writer, (C.GroupLootTake)packet); break;
                case PacketOpcode.C_GroupLootVote: MemoryPackSerializer.Serialize(writer, (C.GroupLootVote)packet); break;
                case PacketOpcode.C_GroupNotify: MemoryPackSerializer.Serialize(writer, (C.GroupNotify)packet); break;
                case PacketOpcode.C_GroupRemove: MemoryPackSerializer.Serialize(writer, (C.GroupRemove)packet); break;
                case PacketOpcode.C_GroupRequest: MemoryPackSerializer.Serialize(writer, (C.GroupRequest)packet); break;
                case PacketOpcode.C_GroupResponse: MemoryPackSerializer.Serialize(writer, (C.GroupResponse)packet); break;
                case PacketOpcode.C_GroupSwitch: MemoryPackSerializer.Serialize(writer, (C.GroupSwitch)packet); break;
                case PacketOpcode.C_GuildColour: MemoryPackSerializer.Serialize(writer, (C.GuildColour)packet); break;
                case PacketOpcode.C_GuildCreate: MemoryPackSerializer.Serialize(writer, (C.GuildCreate)packet); break;
                case PacketOpcode.C_GuildEditMember: MemoryPackSerializer.Serialize(writer, (C.GuildEditMember)packet); break;
                case PacketOpcode.C_GuildEditNotice: MemoryPackSerializer.Serialize(writer, (C.GuildEditNotice)packet); break;
                case PacketOpcode.C_GuildFlag: MemoryPackSerializer.Serialize(writer, (C.GuildFlag)packet); break;
                case PacketOpcode.C_GuildIncreaseMember: MemoryPackSerializer.Serialize(writer, (C.GuildIncreaseMember)packet); break;
                case PacketOpcode.C_GuildIncreaseStorage: MemoryPackSerializer.Serialize(writer, (C.GuildIncreaseStorage)packet); break;
                case PacketOpcode.C_GuildInviteMember: MemoryPackSerializer.Serialize(writer, (C.GuildInviteMember)packet); break;
                case PacketOpcode.C_GuildKickMember: MemoryPackSerializer.Serialize(writer, (C.GuildKickMember)packet); break;
                case PacketOpcode.C_GuildRepairCastleGates: MemoryPackSerializer.Serialize(writer, (C.GuildRepairCastleGates)packet); break;
                case PacketOpcode.C_GuildRepairCastleGuards: MemoryPackSerializer.Serialize(writer, (C.GuildRepairCastleGuards)packet); break;
                case PacketOpcode.C_GuildRequestConquest: MemoryPackSerializer.Serialize(writer, (C.GuildRequestConquest)packet); break;
                case PacketOpcode.C_GuildResponse: MemoryPackSerializer.Serialize(writer, (C.GuildResponse)packet); break;
                case PacketOpcode.C_GuildTax: MemoryPackSerializer.Serialize(writer, (C.GuildTax)packet); break;
                case PacketOpcode.C_GuildToggleCastleGates: MemoryPackSerializer.Serialize(writer, (C.GuildToggleCastleGates)packet); break;
                case PacketOpcode.C_GuildWar: MemoryPackSerializer.Serialize(writer, (C.GuildWar)packet); break;
                case PacketOpcode.C_HairChange: MemoryPackSerializer.Serialize(writer, (C.HairChange)packet); break;
                case PacketOpcode.C_Harvest: MemoryPackSerializer.Serialize(writer, (C.Harvest)packet); break;
                case PacketOpcode.C_HelmetToggle: MemoryPackSerializer.Serialize(writer, (C.HelmetToggle)packet); break;
                case PacketOpcode.C_Hermit: MemoryPackSerializer.Serialize(writer, (C.Hermit)packet); break;
                case PacketOpcode.C_IncreaseDiscipline: MemoryPackSerializer.Serialize(writer, (C.IncreaseDiscipline)packet); break;
                case PacketOpcode.C_Inspect: MemoryPackSerializer.Serialize(writer, (C.Inspect)packet); break;
                case PacketOpcode.C_ItemDelete: MemoryPackSerializer.Serialize(writer, (C.ItemDelete)packet); break;
                case PacketOpcode.C_ItemDrop: MemoryPackSerializer.Serialize(writer, (C.ItemDrop)packet); break;
                case PacketOpcode.C_ItemLock: MemoryPackSerializer.Serialize(writer, (C.ItemLock)packet); break;
                case PacketOpcode.C_ItemMove: MemoryPackSerializer.Serialize(writer, (C.ItemMove)packet); break;
                case PacketOpcode.C_ItemSort: MemoryPackSerializer.Serialize(writer, (C.ItemSort)packet); break;
                case PacketOpcode.C_ItemSplit: MemoryPackSerializer.Serialize(writer, (C.ItemSplit)packet); break;
                case PacketOpcode.C_ItemUse: MemoryPackSerializer.Serialize(writer, (C.ItemUse)packet); break;
                case PacketOpcode.C_JoinInstance: MemoryPackSerializer.Serialize(writer, (C.JoinInstance)packet); break;
                case PacketOpcode.C_JoinStarterGuild: MemoryPackSerializer.Serialize(writer, (C.JoinStarterGuild)packet); break;
                case PacketOpcode.C_Login: MemoryPackSerializer.Serialize(writer, (C.Login)packet); break;
                case PacketOpcode.C_Logout: MemoryPackSerializer.Serialize(writer, (C.Logout)packet); break;
                case PacketOpcode.C_LootBoxConfirmSelection: MemoryPackSerializer.Serialize(writer, (C.LootBoxConfirmSelection)packet); break;
                case PacketOpcode.C_LootBoxOpen: MemoryPackSerializer.Serialize(writer, (C.LootBoxOpen)packet); break;
                case PacketOpcode.C_LootBoxReroll: MemoryPackSerializer.Serialize(writer, (C.LootBoxReroll)packet); break;
                case PacketOpcode.C_LootBoxReveal: MemoryPackSerializer.Serialize(writer, (C.LootBoxReveal)packet); break;
                case PacketOpcode.C_LootBoxTakeItems: MemoryPackSerializer.Serialize(writer, (C.LootBoxTakeItems)packet); break;
                case PacketOpcode.C_Magic: MemoryPackSerializer.Serialize(writer, (C.Magic)packet); break;
                case PacketOpcode.C_MagicKey: MemoryPackSerializer.Serialize(writer, (C.MagicKey)packet); break;
                case PacketOpcode.C_MagicToggle: MemoryPackSerializer.Serialize(writer, (C.MagicToggle)packet); break;
                case PacketOpcode.C_MailDelete: MemoryPackSerializer.Serialize(writer, (C.MailDelete)packet); break;
                case PacketOpcode.C_MailGetItem: MemoryPackSerializer.Serialize(writer, (C.MailGetItem)packet); break;
                case PacketOpcode.C_MailOpened: MemoryPackSerializer.Serialize(writer, (C.MailOpened)packet); break;
                case PacketOpcode.C_MailSend: MemoryPackSerializer.Serialize(writer, (C.MailSend)packet); break;
                case PacketOpcode.C_MarketPlaceBuy: MemoryPackSerializer.Serialize(writer, (C.MarketPlaceBuy)packet); break;
                case PacketOpcode.C_MarketPlaceCancelConsign: MemoryPackSerializer.Serialize(writer, (C.MarketPlaceCancelConsign)packet); break;
                case PacketOpcode.C_MarketPlaceConsign: MemoryPackSerializer.Serialize(writer, (C.MarketPlaceConsign)packet); break;
                case PacketOpcode.C_MarketPlaceHistory: MemoryPackSerializer.Serialize(writer, (C.MarketPlaceHistory)packet); break;
                case PacketOpcode.C_MarketPlaceSearch: MemoryPackSerializer.Serialize(writer, (C.MarketPlaceSearch)packet); break;
                case PacketOpcode.C_MarketPlaceSearchIndex: MemoryPackSerializer.Serialize(writer, (C.MarketPlaceSearchIndex)packet); break;
                case PacketOpcode.C_MarketPlaceStoreBuy: MemoryPackSerializer.Serialize(writer, (C.MarketPlaceStoreBuy)packet); break;
                case PacketOpcode.C_MarriageMakeRing: MemoryPackSerializer.Serialize(writer, (C.MarriageMakeRing)packet); break;
                case PacketOpcode.C_MarriageResponse: MemoryPackSerializer.Serialize(writer, (C.MarriageResponse)packet); break;
                case PacketOpcode.C_MarriageTeleport: MemoryPackSerializer.Serialize(writer, (C.MarriageTeleport)packet); break;
                case PacketOpcode.C_MilestoneActive: MemoryPackSerializer.Serialize(writer, (C.MilestoneActive)packet); break;
                case PacketOpcode.C_MilestoneClaim: MemoryPackSerializer.Serialize(writer, (C.MilestoneClaim)packet); break;
                case PacketOpcode.C_MilestoneNotify: MemoryPackSerializer.Serialize(writer, (C.MilestoneNotify)packet); break;
                case PacketOpcode.C_Mining: MemoryPackSerializer.Serialize(writer, (C.Mining)packet); break;
                case PacketOpcode.C_Mount: MemoryPackSerializer.Serialize(writer, (C.Mount)packet); break;
                case PacketOpcode.C_Move: MemoryPackSerializer.Serialize(writer, (C.Move)packet); break;
                case PacketOpcode.C_NPCAccessoryLevelUp: MemoryPackSerializer.Serialize(writer, (C.NPCAccessoryLevelUp)packet); break;
                case PacketOpcode.C_NPCAccessoryRefine: MemoryPackSerializer.Serialize(writer, (C.NPCAccessoryRefine)packet); break;
                case PacketOpcode.C_NPCAccessoryReset: MemoryPackSerializer.Serialize(writer, (C.NPCAccessoryReset)packet); break;
                case PacketOpcode.C_NPCAccessoryUpgrade: MemoryPackSerializer.Serialize(writer, (C.NPCAccessoryUpgrade)packet); break;
                case PacketOpcode.C_NPCButton: MemoryPackSerializer.Serialize(writer, (C.NPCButton)packet); break;
                case PacketOpcode.C_NPCBuy: MemoryPackSerializer.Serialize(writer, (C.NPCBuy)packet); break;
                case PacketOpcode.C_NPCCall: MemoryPackSerializer.Serialize(writer, (C.NPCCall)packet); break;
                case PacketOpcode.C_NPCClose: MemoryPackSerializer.Serialize(writer, (C.NPCClose)packet); break;
                case PacketOpcode.C_NPCFragment: MemoryPackSerializer.Serialize(writer, (C.NPCFragment)packet); break;
                case PacketOpcode.C_NPCMasterRefine: MemoryPackSerializer.Serialize(writer, (C.NPCMasterRefine)packet); break;
                case PacketOpcode.C_NPCMasterRefineEvaluate: MemoryPackSerializer.Serialize(writer, (C.NPCMasterRefineEvaluate)packet); break;
                case PacketOpcode.C_NPCRefine: MemoryPackSerializer.Serialize(writer, (C.NPCRefine)packet); break;
                case PacketOpcode.C_NPCRefineRetrieve: MemoryPackSerializer.Serialize(writer, (C.NPCRefineRetrieve)packet); break;
                case PacketOpcode.C_NPCRefinementStone: MemoryPackSerializer.Serialize(writer, (C.NPCRefinementStone)packet); break;
                case PacketOpcode.C_NPCRepair: MemoryPackSerializer.Serialize(writer, (C.NPCRepair)packet); break;
                case PacketOpcode.C_NPCRoll: MemoryPackSerializer.Serialize(writer, (C.NPCRoll)packet); break;
                case PacketOpcode.C_NPCRollResult: MemoryPackSerializer.Serialize(writer, (C.NPCRollResult)packet); break;
                case PacketOpcode.C_NPCSell: MemoryPackSerializer.Serialize(writer, (C.NPCSell)packet); break;
                case PacketOpcode.C_NPCSocketCombine: MemoryPackSerializer.Serialize(writer, (C.NPCSocketCombine)packet); break;
                case PacketOpcode.C_NPCSocketItem: MemoryPackSerializer.Serialize(writer, (C.NPCSocketItem)packet); break;
                case PacketOpcode.C_NPCWeaponCraft: MemoryPackSerializer.Serialize(writer, (C.NPCWeaponCraft)packet); break;
                case PacketOpcode.C_NameChange: MemoryPackSerializer.Serialize(writer, (C.NameChange)packet); break;
                case PacketOpcode.C_NewAccount: MemoryPackSerializer.Serialize(writer, (C.NewAccount)packet); break;
                case PacketOpcode.C_NewCharacter: MemoryPackSerializer.Serialize(writer, (C.NewCharacter)packet); break;
                case PacketOpcode.C_ObservableSwitch: MemoryPackSerializer.Serialize(writer, (C.ObservableSwitch)packet); break;
                case PacketOpcode.C_ObserverRequest: MemoryPackSerializer.Serialize(writer, (C.ObserverRequest)packet); break;
                case PacketOpcode.C_PickUp: MemoryPackSerializer.Serialize(writer, (C.PickUp)packet); break;
                case PacketOpcode.C_QuestAbandon: MemoryPackSerializer.Serialize(writer, (C.QuestAbandon)packet); break;
                case PacketOpcode.C_QuestAccept: MemoryPackSerializer.Serialize(writer, (C.QuestAccept)packet); break;
                case PacketOpcode.C_QuestComplete: MemoryPackSerializer.Serialize(writer, (C.QuestComplete)packet); break;
                case PacketOpcode.C_QuestTrack: MemoryPackSerializer.Serialize(writer, (C.QuestTrack)packet); break;
                case PacketOpcode.C_RangeAttack: MemoryPackSerializer.Serialize(writer, (C.RangeAttack)packet); break;
                case PacketOpcode.C_RankRequest: MemoryPackSerializer.Serialize(writer, (C.RankRequest)packet); break;
                case PacketOpcode.C_RankSearch: MemoryPackSerializer.Serialize(writer, (C.RankSearch)packet); break;
                case PacketOpcode.C_RequestActivationKey: MemoryPackSerializer.Serialize(writer, (C.RequestActivationKey)packet); break;
                case PacketOpcode.C_RequestPasswordReset: MemoryPackSerializer.Serialize(writer, (C.RequestPasswordReset)packet); break;
                case PacketOpcode.C_ResetPassword: MemoryPackSerializer.Serialize(writer, (C.ResetPassword)packet); break;
                case PacketOpcode.C_SelectLanguage: MemoryPackSerializer.Serialize(writer, (C.SelectLanguage)packet); break;
                case PacketOpcode.C_SendCompanionFilters: MemoryPackSerializer.Serialize(writer, (C.SendCompanionFilters)packet); break;
                case PacketOpcode.C_StartGame: MemoryPackSerializer.Serialize(writer, (C.StartGame)packet); break;
                case PacketOpcode.C_Taming: MemoryPackSerializer.Serialize(writer, (C.Taming)packet); break;
                case PacketOpcode.C_TamingSuccess: MemoryPackSerializer.Serialize(writer, (C.TamingSuccess)packet); break;
                case PacketOpcode.C_TeleportRing: MemoryPackSerializer.Serialize(writer, (C.TeleportRing)packet); break;
                case PacketOpcode.C_TownRevive: MemoryPackSerializer.Serialize(writer, (C.TownRevive)packet); break;
                case PacketOpcode.C_TradeAddGold: MemoryPackSerializer.Serialize(writer, (C.TradeAddGold)packet); break;
                case PacketOpcode.C_TradeAddItem: MemoryPackSerializer.Serialize(writer, (C.TradeAddItem)packet); break;
                case PacketOpcode.C_TradeClose: MemoryPackSerializer.Serialize(writer, (C.TradeClose)packet); break;
                case PacketOpcode.C_TradeConfirm: MemoryPackSerializer.Serialize(writer, (C.TradeConfirm)packet); break;
                case PacketOpcode.C_TradeRequest: MemoryPackSerializer.Serialize(writer, (C.TradeRequest)packet); break;
                case PacketOpcode.C_TradeRequestResponse: MemoryPackSerializer.Serialize(writer, (C.TradeRequestResponse)packet); break;
                case PacketOpcode.C_Turn: MemoryPackSerializer.Serialize(writer, (C.Turn)packet); break;
                case PacketOpcode.S_Activation: MemoryPackSerializer.Serialize(writer, (S.Activation)packet); break;
                case PacketOpcode.S_AutoPathChanged: MemoryPackSerializer.Serialize(writer, (S.AutoPathChanged)packet); break;
                case PacketOpcode.S_BlockAdd: MemoryPackSerializer.Serialize(writer, (S.BlockAdd)packet); break;
                case PacketOpcode.S_BlockRemove: MemoryPackSerializer.Serialize(writer, (S.BlockRemove)packet); break;
                case PacketOpcode.S_BuffAdd: MemoryPackSerializer.Serialize(writer, (S.BuffAdd)packet); break;
                case PacketOpcode.S_BuffChanged: MemoryPackSerializer.Serialize(writer, (S.BuffChanged)packet); break;
                case PacketOpcode.S_BuffPaused: MemoryPackSerializer.Serialize(writer, (S.BuffPaused)packet); break;
                case PacketOpcode.S_BuffRemove: MemoryPackSerializer.Serialize(writer, (S.BuffRemove)packet); break;
                case PacketOpcode.S_BuffTime: MemoryPackSerializer.Serialize(writer, (S.BuffTime)packet); break;
                case PacketOpcode.S_BundleClose: MemoryPackSerializer.Serialize(writer, (S.BundleClose)packet); break;
                case PacketOpcode.S_BundleOpen: MemoryPackSerializer.Serialize(writer, (S.BundleOpen)packet); break;
                case PacketOpcode.S_ChangeAttackMode: MemoryPackSerializer.Serialize(writer, (S.ChangeAttackMode)packet); break;
                case PacketOpcode.S_ChangePassword: MemoryPackSerializer.Serialize(writer, (S.ChangePassword)packet); break;
                case PacketOpcode.S_ChangePetMode: MemoryPackSerializer.Serialize(writer, (S.ChangePetMode)packet); break;
                case PacketOpcode.S_Chat: MemoryPackSerializer.Serialize(writer, (S.Chat)packet); break;
                case PacketOpcode.S_CombatTime: MemoryPackSerializer.Serialize(writer, (S.CombatTime)packet); break;
                case PacketOpcode.S_CompanionAdopt: MemoryPackSerializer.Serialize(writer, (S.CompanionAdopt)packet); break;
                case PacketOpcode.S_CompanionItemsGained: MemoryPackSerializer.Serialize(writer, (S.CompanionItemsGained)packet); break;
                case PacketOpcode.S_CompanionRelease: MemoryPackSerializer.Serialize(writer, (S.CompanionRelease)packet); break;
                case PacketOpcode.S_CompanionRetrieve: MemoryPackSerializer.Serialize(writer, (S.CompanionRetrieve)packet); break;
                case PacketOpcode.S_CompanionShapeUpdate: MemoryPackSerializer.Serialize(writer, (S.CompanionShapeUpdate)packet); break;
                case PacketOpcode.S_CompanionSkillUpdate: MemoryPackSerializer.Serialize(writer, (S.CompanionSkillUpdate)packet); break;
                case PacketOpcode.S_CompanionStore: MemoryPackSerializer.Serialize(writer, (S.CompanionStore)packet); break;
                case PacketOpcode.S_CompanionUnlock: MemoryPackSerializer.Serialize(writer, (S.CompanionUnlock)packet); break;
                case PacketOpcode.S_CompanionUpdate: MemoryPackSerializer.Serialize(writer, (S.CompanionUpdate)packet); break;
                case PacketOpcode.S_CompanionWeightUpdate: MemoryPackSerializer.Serialize(writer, (S.CompanionWeightUpdate)packet); break;
                case PacketOpcode.S_CraftingEnded: MemoryPackSerializer.Serialize(writer, (S.CraftingEnded)packet); break;
                case PacketOpcode.S_CraftingStarted: MemoryPackSerializer.Serialize(writer, (S.CraftingStarted)packet); break;
                case PacketOpcode.S_CraftingState: MemoryPackSerializer.Serialize(writer, (S.CraftingState)packet); break;
                case PacketOpcode.S_CurrencyChanged: MemoryPackSerializer.Serialize(writer, (S.CurrencyChanged)packet); break;
                case PacketOpcode.S_DataObjectHealthMana: MemoryPackSerializer.Serialize(writer, (S.DataObjectHealthMana)packet); break;
                case PacketOpcode.S_DataObjectItem: MemoryPackSerializer.Serialize(writer, (S.DataObjectItem)packet); break;
                case PacketOpcode.S_DataObjectLocation: MemoryPackSerializer.Serialize(writer, (S.DataObjectLocation)packet); break;
                case PacketOpcode.S_DataObjectMaxHealthMana: MemoryPackSerializer.Serialize(writer, (S.DataObjectMaxHealthMana)packet); break;
                case PacketOpcode.S_DataObjectMonster: MemoryPackSerializer.Serialize(writer, (S.DataObjectMonster)packet); break;
                case PacketOpcode.S_DataObjectPlayer: MemoryPackSerializer.Serialize(writer, (S.DataObjectPlayer)packet); break;
                case PacketOpcode.S_DataObjectRemove: MemoryPackSerializer.Serialize(writer, (S.DataObjectRemove)packet); break;
                case PacketOpcode.S_DayChanged: MemoryPackSerializer.Serialize(writer, (S.DayChanged)packet); break;
                case PacketOpcode.S_DeleteCharacter: MemoryPackSerializer.Serialize(writer, (S.DeleteCharacter)packet); break;
                case PacketOpcode.S_DisciplineExperienceChanged: MemoryPackSerializer.Serialize(writer, (S.DisciplineExperienceChanged)packet); break;
                case PacketOpcode.S_DisciplineUpdate: MemoryPackSerializer.Serialize(writer, (S.DisciplineUpdate)packet); break;
                case PacketOpcode.S_FishingStats: MemoryPackSerializer.Serialize(writer, (S.FishingStats)packet); break;
                case PacketOpcode.S_FocusChanged: MemoryPackSerializer.Serialize(writer, (S.FocusChanged)packet); break;
                case PacketOpcode.S_FortuneUpdate: MemoryPackSerializer.Serialize(writer, (S.FortuneUpdate)packet); break;
                case PacketOpcode.S_FriendAdd: MemoryPackSerializer.Serialize(writer, (S.FriendAdd)packet); break;
                case PacketOpcode.S_FriendRemove: MemoryPackSerializer.Serialize(writer, (S.FriendRemove)packet); break;
                case PacketOpcode.S_FriendUpdate: MemoryPackSerializer.Serialize(writer, (S.FriendUpdate)packet); break;
                case PacketOpcode.S_GainedExperience: MemoryPackSerializer.Serialize(writer, (S.GainedExperience)packet); break;
                case PacketOpcode.S_GameLogout: MemoryPackSerializer.Serialize(writer, (S.GameLogout)packet); break;
                case PacketOpcode.S_GameStoreData: MemoryPackSerializer.Serialize(writer, (S.GameStoreData)packet); break;
                case PacketOpcode.S_GameStoreFavouriteChanged: MemoryPackSerializer.Serialize(writer, (S.GameStoreFavouriteChanged)packet); break;
                case PacketOpcode.S_GameStoreGift: MemoryPackSerializer.Serialize(writer, (S.GameStoreGift)packet); break;
                case PacketOpcode.S_GameStoreTopItems: MemoryPackSerializer.Serialize(writer, (S.GameStoreTopItems)packet); break;
                case PacketOpcode.S_GroupInvite: MemoryPackSerializer.Serialize(writer, (S.GroupInvite)packet); break;
                case PacketOpcode.S_GroupLFG: MemoryPackSerializer.Serialize(writer, (S.GroupLFG)packet); break;
                case PacketOpcode.S_GroupLootResult: MemoryPackSerializer.Serialize(writer, (S.GroupLootResult)packet); break;
                case PacketOpcode.S_GroupLootUpdate: MemoryPackSerializer.Serialize(writer, (S.GroupLootUpdate)packet); break;
                case PacketOpcode.S_GroupLootVotePrompt: MemoryPackSerializer.Serialize(writer, (S.GroupLootVotePrompt)packet); break;
                case PacketOpcode.S_GroupMember: MemoryPackSerializer.Serialize(writer, (S.GroupMember)packet); break;
                case PacketOpcode.S_GroupRemove: MemoryPackSerializer.Serialize(writer, (S.GroupRemove)packet); break;
                case PacketOpcode.S_GroupRequest: MemoryPackSerializer.Serialize(writer, (S.GroupRequest)packet); break;
                case PacketOpcode.S_GroupSwitch: MemoryPackSerializer.Serialize(writer, (S.GroupSwitch)packet); break;
                case PacketOpcode.S_GroupUpdate: MemoryPackSerializer.Serialize(writer, (S.GroupUpdate)packet); break;
                case PacketOpcode.S_GuildCastleInfo: MemoryPackSerializer.Serialize(writer, (S.GuildCastleInfo)packet); break;
                case PacketOpcode.S_GuildChanged: MemoryPackSerializer.Serialize(writer, (S.GuildChanged)packet); break;
                case PacketOpcode.S_GuildConquestDate: MemoryPackSerializer.Serialize(writer, (S.GuildConquestDate)packet); break;
                case PacketOpcode.S_GuildConquestFinished: MemoryPackSerializer.Serialize(writer, (S.GuildConquestFinished)packet); break;
                case PacketOpcode.S_GuildConquestStarted: MemoryPackSerializer.Serialize(writer, (S.GuildConquestStarted)packet); break;
                case PacketOpcode.S_GuildCreate: MemoryPackSerializer.Serialize(writer, (S.GuildCreate)packet); break;
                case PacketOpcode.S_GuildDayReset: MemoryPackSerializer.Serialize(writer, (S.GuildDayReset)packet); break;
                case PacketOpcode.S_GuildFundsChanged: MemoryPackSerializer.Serialize(writer, (S.GuildFundsChanged)packet); break;
                case PacketOpcode.S_GuildGetItem: MemoryPackSerializer.Serialize(writer, (S.GuildGetItem)packet); break;
                case PacketOpcode.S_GuildIncreaseMember: MemoryPackSerializer.Serialize(writer, (S.GuildIncreaseMember)packet); break;
                case PacketOpcode.S_GuildIncreaseStorage: MemoryPackSerializer.Serialize(writer, (S.GuildIncreaseStorage)packet); break;
                case PacketOpcode.S_GuildInfo: MemoryPackSerializer.Serialize(writer, (S.GuildInfo)packet); break;
                case PacketOpcode.S_GuildInvite: MemoryPackSerializer.Serialize(writer, (S.GuildInvite)packet); break;
                case PacketOpcode.S_GuildInviteMember: MemoryPackSerializer.Serialize(writer, (S.GuildInviteMember)packet); break;
                case PacketOpcode.S_GuildKick: MemoryPackSerializer.Serialize(writer, (S.GuildKick)packet); break;
                case PacketOpcode.S_GuildMemberContribution: MemoryPackSerializer.Serialize(writer, (S.GuildMemberContribution)packet); break;
                case PacketOpcode.S_GuildMemberOffline: MemoryPackSerializer.Serialize(writer, (S.GuildMemberOffline)packet); break;
                case PacketOpcode.S_GuildMemberOnline: MemoryPackSerializer.Serialize(writer, (S.GuildMemberOnline)packet); break;
                case PacketOpcode.S_GuildNewItem: MemoryPackSerializer.Serialize(writer, (S.GuildNewItem)packet); break;
                case PacketOpcode.S_GuildNoticeChanged: MemoryPackSerializer.Serialize(writer, (S.GuildNoticeChanged)packet); break;
                case PacketOpcode.S_GuildStats: MemoryPackSerializer.Serialize(writer, (S.GuildStats)packet); break;
                case PacketOpcode.S_GuildTax: MemoryPackSerializer.Serialize(writer, (S.GuildTax)packet); break;
                case PacketOpcode.S_GuildUpdate: MemoryPackSerializer.Serialize(writer, (S.GuildUpdate)packet); break;
                case PacketOpcode.S_GuildWar: MemoryPackSerializer.Serialize(writer, (S.GuildWar)packet); break;
                case PacketOpcode.S_GuildWarFinished: MemoryPackSerializer.Serialize(writer, (S.GuildWarFinished)packet); break;
                case PacketOpcode.S_GuildWarStarted: MemoryPackSerializer.Serialize(writer, (S.GuildWarStarted)packet); break;
                case PacketOpcode.S_HealthChanged: MemoryPackSerializer.Serialize(writer, (S.HealthChanged)packet); break;
                case PacketOpcode.S_HelmetToggle: MemoryPackSerializer.Serialize(writer, (S.HelmetToggle)packet); break;
                case PacketOpcode.S_InformMaxExperience: MemoryPackSerializer.Serialize(writer, (S.InformMaxExperience)packet); break;
                case PacketOpcode.S_Inspect: MemoryPackSerializer.Serialize(writer, (S.Inspect)packet); break;
                case PacketOpcode.S_ItemAcessoryRefined: MemoryPackSerializer.Serialize(writer, (S.ItemAcessoryRefined)packet); break;
                case PacketOpcode.S_ItemChanged: MemoryPackSerializer.Serialize(writer, (S.ItemChanged)packet); break;
                case PacketOpcode.S_ItemDelete: MemoryPackSerializer.Serialize(writer, (S.ItemDelete)packet); break;
                case PacketOpcode.S_ItemDurability: MemoryPackSerializer.Serialize(writer, (S.ItemDurability)packet); break;
                case PacketOpcode.S_ItemExperience: MemoryPackSerializer.Serialize(writer, (S.ItemExperience)packet); break;
                case PacketOpcode.S_ItemLock: MemoryPackSerializer.Serialize(writer, (S.ItemLock)packet); break;
                case PacketOpcode.S_ItemMove: MemoryPackSerializer.Serialize(writer, (S.ItemMove)packet); break;
                case PacketOpcode.S_ItemSort: MemoryPackSerializer.Serialize(writer, (S.ItemSort)packet); break;
                case PacketOpcode.S_ItemSplit: MemoryPackSerializer.Serialize(writer, (S.ItemSplit)packet); break;
                case PacketOpcode.S_ItemStatsChanged: MemoryPackSerializer.Serialize(writer, (S.ItemStatsChanged)packet); break;
                case PacketOpcode.S_ItemStatsRefreshed: MemoryPackSerializer.Serialize(writer, (S.ItemStatsRefreshed)packet); break;
                case PacketOpcode.S_ItemUseDelay: MemoryPackSerializer.Serialize(writer, (S.ItemUseDelay)packet); break;
                case PacketOpcode.S_ItemsChanged: MemoryPackSerializer.Serialize(writer, (S.ItemsChanged)packet); break;
                case PacketOpcode.S_ItemsGained: MemoryPackSerializer.Serialize(writer, (S.ItemsGained)packet); break;
                case PacketOpcode.S_JoinInstance: MemoryPackSerializer.Serialize(writer, (S.JoinInstance)packet); break;
                case PacketOpcode.S_LevelChanged: MemoryPackSerializer.Serialize(writer, (S.LevelChanged)packet); break;
                case PacketOpcode.S_Login: MemoryPackSerializer.Serialize(writer, (S.Login)packet); break;
                case PacketOpcode.S_LootBoxClose: MemoryPackSerializer.Serialize(writer, (S.LootBoxClose)packet); break;
                case PacketOpcode.S_LootBoxOpen: MemoryPackSerializer.Serialize(writer, (S.LootBoxOpen)packet); break;
                case PacketOpcode.S_MagicCooldown: MemoryPackSerializer.Serialize(writer, (S.MagicCooldown)packet); break;
                case PacketOpcode.S_MagicLeveled: MemoryPackSerializer.Serialize(writer, (S.MagicLeveled)packet); break;
                case PacketOpcode.S_MagicToggle: MemoryPackSerializer.Serialize(writer, (S.MagicToggle)packet); break;
                case PacketOpcode.S_MailDelete: MemoryPackSerializer.Serialize(writer, (S.MailDelete)packet); break;
                case PacketOpcode.S_MailItemDelete: MemoryPackSerializer.Serialize(writer, (S.MailItemDelete)packet); break;
                case PacketOpcode.S_MailList: MemoryPackSerializer.Serialize(writer, (S.MailList)packet); break;
                case PacketOpcode.S_MailNew: MemoryPackSerializer.Serialize(writer, (S.MailNew)packet); break;
                case PacketOpcode.S_MailSend: MemoryPackSerializer.Serialize(writer, (S.MailSend)packet); break;
                case PacketOpcode.S_ManaChanged: MemoryPackSerializer.Serialize(writer, (S.ManaChanged)packet); break;
                case PacketOpcode.S_MapChanged: MemoryPackSerializer.Serialize(writer, (S.MapChanged)packet); break;
                case PacketOpcode.S_MapEffect: MemoryPackSerializer.Serialize(writer, (S.MapEffect)packet); break;
                case PacketOpcode.S_MarketPlaceBuy: MemoryPackSerializer.Serialize(writer, (S.MarketPlaceBuy)packet); break;
                case PacketOpcode.S_MarketPlaceConsign: MemoryPackSerializer.Serialize(writer, (S.MarketPlaceConsign)packet); break;
                case PacketOpcode.S_MarketPlaceConsignChanged: MemoryPackSerializer.Serialize(writer, (S.MarketPlaceConsignChanged)packet); break;
                case PacketOpcode.S_MarketPlaceHistory: MemoryPackSerializer.Serialize(writer, (S.MarketPlaceHistory)packet); break;
                case PacketOpcode.S_MarketPlaceSearch: MemoryPackSerializer.Serialize(writer, (S.MarketPlaceSearch)packet); break;
                case PacketOpcode.S_MarketPlaceSearchCount: MemoryPackSerializer.Serialize(writer, (S.MarketPlaceSearchCount)packet); break;
                case PacketOpcode.S_MarketPlaceSearchIndex: MemoryPackSerializer.Serialize(writer, (S.MarketPlaceSearchIndex)packet); break;
                case PacketOpcode.S_MarketPlaceStoreBuy: MemoryPackSerializer.Serialize(writer, (S.MarketPlaceStoreBuy)packet); break;
                case PacketOpcode.S_MarriageInfo: MemoryPackSerializer.Serialize(writer, (S.MarriageInfo)packet); break;
                case PacketOpcode.S_MarriageInvite: MemoryPackSerializer.Serialize(writer, (S.MarriageInvite)packet); break;
                case PacketOpcode.S_MarriageMakeRing: MemoryPackSerializer.Serialize(writer, (S.MarriageMakeRing)packet); break;
                case PacketOpcode.S_MarriageOnlineChanged: MemoryPackSerializer.Serialize(writer, (S.MarriageOnlineChanged)packet); break;
                case PacketOpcode.S_MarriageRemoveRing: MemoryPackSerializer.Serialize(writer, (S.MarriageRemoveRing)packet); break;
                case PacketOpcode.S_MilestoneEarned: MemoryPackSerializer.Serialize(writer, (S.MilestoneEarned)packet); break;
                case PacketOpcode.S_MountFailed: MemoryPackSerializer.Serialize(writer, (S.MountFailed)packet); break;
                case PacketOpcode.S_NPCAccessoryLevelUp: MemoryPackSerializer.Serialize(writer, (S.NPCAccessoryLevelUp)packet); break;
                case PacketOpcode.S_NPCAccessoryRefine: MemoryPackSerializer.Serialize(writer, (S.NPCAccessoryRefine)packet); break;
                case PacketOpcode.S_NPCAccessoryUpgrade: MemoryPackSerializer.Serialize(writer, (S.NPCAccessoryUpgrade)packet); break;
                case PacketOpcode.S_NPCClose: MemoryPackSerializer.Serialize(writer, (S.NPCClose)packet); break;
                case PacketOpcode.S_NPCMasterRefine: MemoryPackSerializer.Serialize(writer, (S.NPCMasterRefine)packet); break;
                case PacketOpcode.S_NPCRefine: MemoryPackSerializer.Serialize(writer, (S.NPCRefine)packet); break;
                case PacketOpcode.S_NPCRefineRetrieve: MemoryPackSerializer.Serialize(writer, (S.NPCRefineRetrieve)packet); break;
                case PacketOpcode.S_NPCRefinementStone: MemoryPackSerializer.Serialize(writer, (S.NPCRefinementStone)packet); break;
                case PacketOpcode.S_NPCRepair: MemoryPackSerializer.Serialize(writer, (S.NPCRepair)packet); break;
                case PacketOpcode.S_NPCResponse: MemoryPackSerializer.Serialize(writer, (S.NPCResponse)packet); break;
                case PacketOpcode.S_NPCRoll: MemoryPackSerializer.Serialize(writer, (S.NPCRoll)packet); break;
                case PacketOpcode.S_NPCSocketCombine: MemoryPackSerializer.Serialize(writer, (S.NPCSocketCombine)packet); break;
                case PacketOpcode.S_NPCSocketItem: MemoryPackSerializer.Serialize(writer, (S.NPCSocketItem)packet); break;
                case PacketOpcode.S_NPCWeaponCraft: MemoryPackSerializer.Serialize(writer, (S.NPCWeaponCraft)packet); break;
                case PacketOpcode.S_NewAccount: MemoryPackSerializer.Serialize(writer, (S.NewAccount)packet); break;
                case PacketOpcode.S_NewCharacter: MemoryPackSerializer.Serialize(writer, (S.NewCharacter)packet); break;
                case PacketOpcode.S_NewMagic: MemoryPackSerializer.Serialize(writer, (S.NewMagic)packet); break;
                case PacketOpcode.S_ObjectAttack: MemoryPackSerializer.Serialize(writer, (S.ObjectAttack)packet); break;
                case PacketOpcode.S_ObjectBuffAdd: MemoryPackSerializer.Serialize(writer, (S.ObjectBuffAdd)packet); break;
                case PacketOpcode.S_ObjectBuffRemove: MemoryPackSerializer.Serialize(writer, (S.ObjectBuffRemove)packet); break;
                case PacketOpcode.S_ObjectDash: MemoryPackSerializer.Serialize(writer, (S.ObjectDash)packet); break;
                case PacketOpcode.S_ObjectDied: MemoryPackSerializer.Serialize(writer, (S.ObjectDied)packet); break;
                case PacketOpcode.S_ObjectEffect: MemoryPackSerializer.Serialize(writer, (S.ObjectEffect)packet); break;
                case PacketOpcode.S_ObjectFishing: MemoryPackSerializer.Serialize(writer, (S.ObjectFishing)packet); break;
                case PacketOpcode.S_ObjectHarvest: MemoryPackSerializer.Serialize(writer, (S.ObjectHarvest)packet); break;
                case PacketOpcode.S_ObjectHarvested: MemoryPackSerializer.Serialize(writer, (S.ObjectHarvested)packet); break;
                case PacketOpcode.S_ObjectHide: MemoryPackSerializer.Serialize(writer, (S.ObjectHide)packet); break;
                case PacketOpcode.S_ObjectIdle: MemoryPackSerializer.Serialize(writer, (S.ObjectIdle)packet); break;
                case PacketOpcode.S_ObjectItem: MemoryPackSerializer.Serialize(writer, (S.ObjectItem)packet); break;
                case PacketOpcode.S_ObjectLeveled: MemoryPackSerializer.Serialize(writer, (S.ObjectLeveled)packet); break;
                case PacketOpcode.S_ObjectMagic: MemoryPackSerializer.Serialize(writer, (S.ObjectMagic)packet); break;
                case PacketOpcode.S_ObjectMining: MemoryPackSerializer.Serialize(writer, (S.ObjectMining)packet); break;
                case PacketOpcode.S_ObjectMonster: MemoryPackSerializer.Serialize(writer, (S.ObjectMonster)packet); break;
                case PacketOpcode.S_ObjectMount: MemoryPackSerializer.Serialize(writer, (S.ObjectMount)packet); break;
                case PacketOpcode.S_ObjectMove: MemoryPackSerializer.Serialize(writer, (S.ObjectMove)packet); break;
                case PacketOpcode.S_ObjectNPC: MemoryPackSerializer.Serialize(writer, (S.ObjectNPC)packet); break;
                case PacketOpcode.S_ObjectNameColour: MemoryPackSerializer.Serialize(writer, (S.ObjectNameColour)packet); break;
                case PacketOpcode.S_ObjectPetOwnerChanged: MemoryPackSerializer.Serialize(writer, (S.ObjectPetOwnerChanged)packet); break;
                case PacketOpcode.S_ObjectPlayer: MemoryPackSerializer.Serialize(writer, (S.ObjectPlayer)packet); break;
                case PacketOpcode.S_ObjectPoison: MemoryPackSerializer.Serialize(writer, (S.ObjectPoison)packet); break;
                case PacketOpcode.S_ObjectProjectile: MemoryPackSerializer.Serialize(writer, (S.ObjectProjectile)packet); break;
                case PacketOpcode.S_ObjectPushed: MemoryPackSerializer.Serialize(writer, (S.ObjectPushed)packet); break;
                case PacketOpcode.S_ObjectRangeAttack: MemoryPackSerializer.Serialize(writer, (S.ObjectRangeAttack)packet); break;
                case PacketOpcode.S_ObjectRemove: MemoryPackSerializer.Serialize(writer, (S.ObjectRemove)packet); break;
                case PacketOpcode.S_ObjectRevive: MemoryPackSerializer.Serialize(writer, (S.ObjectRevive)packet); break;
                case PacketOpcode.S_ObjectShow: MemoryPackSerializer.Serialize(writer, (S.ObjectShow)packet); break;
                case PacketOpcode.S_ObjectSpell: MemoryPackSerializer.Serialize(writer, (S.ObjectSpell)packet); break;
                case PacketOpcode.S_ObjectSpellChanged: MemoryPackSerializer.Serialize(writer, (S.ObjectSpellChanged)packet); break;
                case PacketOpcode.S_ObjectStats: MemoryPackSerializer.Serialize(writer, (S.ObjectStats)packet); break;
                case PacketOpcode.S_ObjectStruck: MemoryPackSerializer.Serialize(writer, (S.ObjectStruck)packet); break;
                case PacketOpcode.S_ObjectTaming: MemoryPackSerializer.Serialize(writer, (S.ObjectTaming)packet); break;
                case PacketOpcode.S_ObjectTurn: MemoryPackSerializer.Serialize(writer, (S.ObjectTurn)packet); break;
                case PacketOpcode.S_ObservableSwitch: MemoryPackSerializer.Serialize(writer, (S.ObservableSwitch)packet); break;
                case PacketOpcode.S_PlayerChangeUpdate: MemoryPackSerializer.Serialize(writer, (S.PlayerChangeUpdate)packet); break;
                case PacketOpcode.S_PlayerUpdate: MemoryPackSerializer.Serialize(writer, (S.PlayerUpdate)packet); break;
                case PacketOpcode.S_QuestCancelled: MemoryPackSerializer.Serialize(writer, (S.QuestCancelled)packet); break;
                case PacketOpcode.S_QuestChanged: MemoryPackSerializer.Serialize(writer, (S.QuestChanged)packet); break;
                case PacketOpcode.S_RankSearch: MemoryPackSerializer.Serialize(writer, (S.RankSearch)packet); break;
                case PacketOpcode.S_Rankings: MemoryPackSerializer.Serialize(writer, (S.Rankings)packet); break;
                case PacketOpcode.S_RefineList: MemoryPackSerializer.Serialize(writer, (S.RefineList)packet); break;
                case PacketOpcode.S_RequestActivationKey: MemoryPackSerializer.Serialize(writer, (S.RequestActivationKey)packet); break;
                case PacketOpcode.S_RequestPasswordReset: MemoryPackSerializer.Serialize(writer, (S.RequestPasswordReset)packet); break;
                case PacketOpcode.S_ResetPassword: MemoryPackSerializer.Serialize(writer, (S.ResetPassword)packet); break;
                case PacketOpcode.S_ReviveTimers: MemoryPackSerializer.Serialize(writer, (S.ReviveTimers)packet); break;
                case PacketOpcode.S_SafeZoneChanged: MemoryPackSerializer.Serialize(writer, (S.SafeZoneChanged)packet); break;
                case PacketOpcode.S_SelectLogout: MemoryPackSerializer.Serialize(writer, (S.SelectLogout)packet); break;
                case PacketOpcode.S_SendCompanionFilters: MemoryPackSerializer.Serialize(writer, (S.SendCompanionFilters)packet); break;
                case PacketOpcode.S_SetTimer: MemoryPackSerializer.Serialize(writer, (S.SetTimer)packet); break;
                case PacketOpcode.S_StartGame: MemoryPackSerializer.Serialize(writer, (S.StartGame)packet); break;
                case PacketOpcode.S_StartObserver: MemoryPackSerializer.Serialize(writer, (S.StartObserver)packet); break;
                case PacketOpcode.S_StatsUpdate: MemoryPackSerializer.Serialize(writer, (S.StatsUpdate)packet); break;
                case PacketOpcode.S_StorageSize: MemoryPackSerializer.Serialize(writer, (S.StorageSize)packet); break;
                case PacketOpcode.S_TimeOfDayChanged: MemoryPackSerializer.Serialize(writer, (S.TimeOfDayChanged)packet); break;
                case PacketOpcode.S_TradeAddGold: MemoryPackSerializer.Serialize(writer, (S.TradeAddGold)packet); break;
                case PacketOpcode.S_TradeAddItem: MemoryPackSerializer.Serialize(writer, (S.TradeAddItem)packet); break;
                case PacketOpcode.S_TradeClose: MemoryPackSerializer.Serialize(writer, (S.TradeClose)packet); break;
                case PacketOpcode.S_TradeGoldAdded: MemoryPackSerializer.Serialize(writer, (S.TradeGoldAdded)packet); break;
                case PacketOpcode.S_TradeItemAdded: MemoryPackSerializer.Serialize(writer, (S.TradeItemAdded)packet); break;
                case PacketOpcode.S_TradeOpen: MemoryPackSerializer.Serialize(writer, (S.TradeOpen)packet); break;
                case PacketOpcode.S_TradeRequest: MemoryPackSerializer.Serialize(writer, (S.TradeRequest)packet); break;
                case PacketOpcode.S_TradeUnlock: MemoryPackSerializer.Serialize(writer, (S.TradeUnlock)packet); break;
                case PacketOpcode.S_UserLocation: MemoryPackSerializer.Serialize(writer, (S.UserLocation)packet); break;
                case PacketOpcode.S_UserMilestones: MemoryPackSerializer.Serialize(writer, (S.UserMilestones)packet); break;
                case PacketOpcode.S_WeightUpdate: MemoryPackSerializer.Serialize(writer, (S.WeightUpdate)packet); break;
                default: throw new InvalidDataException($"Unsupported packet opcode for serialization: {packet.Opcode}");
            }
        }

        private static Packet DeserializePayload(PacketOpcode opcode, ReadOnlySequence<byte> payload)
        {
            switch (opcode)
            {
                case PacketOpcode.G_CheckVersion: return (Packet)MemoryPackSerializer.Deserialize<G.CheckVersion>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.G_Connected: return (Packet)MemoryPackSerializer.Deserialize<G.Connected>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.G_Disconnect: return (Packet)MemoryPackSerializer.Deserialize<G.Disconnect>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.G_GoodVersion: return (Packet)MemoryPackSerializer.Deserialize<G.GoodVersion>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.G_Ping: return (Packet)MemoryPackSerializer.Deserialize<G.Ping>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.G_PingResponse: return (Packet)MemoryPackSerializer.Deserialize<G.PingResponse>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.G_Version: return (Packet)MemoryPackSerializer.Deserialize<G.Version>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_Activation: return (Packet)MemoryPackSerializer.Deserialize<C.Activation>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_ArmourDye: return (Packet)MemoryPackSerializer.Deserialize<C.ArmourDye>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_Attack: return (Packet)MemoryPackSerializer.Deserialize<C.Attack>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_AutoPathCancel: return (Packet)MemoryPackSerializer.Deserialize<C.AutoPathCancel>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_AutoPathMoveStarted: return (Packet)MemoryPackSerializer.Deserialize<C.AutoPathMoveStarted>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_AutoPathStart: return (Packet)MemoryPackSerializer.Deserialize<C.AutoPathStart>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_AutoPathWaypoint: return (Packet)MemoryPackSerializer.Deserialize<C.AutoPathWaypoint>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_AutoPotionLinkChanged: return (Packet)MemoryPackSerializer.Deserialize<C.AutoPotionLinkChanged>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_BeltLinkChanged: return (Packet)MemoryPackSerializer.Deserialize<C.BeltLinkChanged>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_BlockAdd: return (Packet)MemoryPackSerializer.Deserialize<C.BlockAdd>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_BlockRemove: return (Packet)MemoryPackSerializer.Deserialize<C.BlockRemove>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_BundleConfirm: return (Packet)MemoryPackSerializer.Deserialize<C.BundleConfirm>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_BundleOpen: return (Packet)MemoryPackSerializer.Deserialize<C.BundleOpen>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_CaptionChange: return (Packet)MemoryPackSerializer.Deserialize<C.CaptionChange>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_ChangeAttackMode: return (Packet)MemoryPackSerializer.Deserialize<C.ChangeAttackMode>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_ChangeOnlineState: return (Packet)MemoryPackSerializer.Deserialize<C.ChangeOnlineState>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_ChangePassword: return (Packet)MemoryPackSerializer.Deserialize<C.ChangePassword>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_ChangePetMode: return (Packet)MemoryPackSerializer.Deserialize<C.ChangePetMode>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_Chat: return (Packet)MemoryPackSerializer.Deserialize<C.Chat>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_CompanionAdopt: return (Packet)MemoryPackSerializer.Deserialize<C.CompanionAdopt>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_CompanionRelease: return (Packet)MemoryPackSerializer.Deserialize<C.CompanionRelease>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_CompanionRetrieve: return (Packet)MemoryPackSerializer.Deserialize<C.CompanionRetrieve>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_CompanionStore: return (Packet)MemoryPackSerializer.Deserialize<C.CompanionStore>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_CompanionUnlock: return (Packet)MemoryPackSerializer.Deserialize<C.CompanionUnlock>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_CraftingCancel: return (Packet)MemoryPackSerializer.Deserialize<C.CraftingCancel>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_CraftingSetFavourite: return (Packet)MemoryPackSerializer.Deserialize<C.CraftingSetFavourite>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_CraftingStart: return (Packet)MemoryPackSerializer.Deserialize<C.CraftingStart>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_CurrencyDrop: return (Packet)MemoryPackSerializer.Deserialize<C.CurrencyDrop>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_DeleteCharacter: return (Packet)MemoryPackSerializer.Deserialize<C.DeleteCharacter>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_FishingCast: return (Packet)MemoryPackSerializer.Deserialize<C.FishingCast>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_FortuneCheck: return (Packet)MemoryPackSerializer.Deserialize<C.FortuneCheck>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_FriendAdd: return (Packet)MemoryPackSerializer.Deserialize<C.FriendAdd>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_FriendRemove: return (Packet)MemoryPackSerializer.Deserialize<C.FriendRemove>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_GameGoldRecharge: return (Packet)MemoryPackSerializer.Deserialize<C.GameGoldRecharge>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_GameStoreFavouriteToggle: return (Packet)MemoryPackSerializer.Deserialize<C.GameStoreFavouriteToggle>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_GameStoreGift: return (Packet)MemoryPackSerializer.Deserialize<C.GameStoreGift>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_GenderChange: return (Packet)MemoryPackSerializer.Deserialize<C.GenderChange>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_GroupInvite: return (Packet)MemoryPackSerializer.Deserialize<C.GroupInvite>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_GroupLFGUpdate: return (Packet)MemoryPackSerializer.Deserialize<C.GroupLFGUpdate>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_GroupLootSettings: return (Packet)MemoryPackSerializer.Deserialize<C.GroupLootSettings>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_GroupLootShare: return (Packet)MemoryPackSerializer.Deserialize<C.GroupLootShare>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_GroupLootTake: return (Packet)MemoryPackSerializer.Deserialize<C.GroupLootTake>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_GroupLootVote: return (Packet)MemoryPackSerializer.Deserialize<C.GroupLootVote>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_GroupNotify: return (Packet)MemoryPackSerializer.Deserialize<C.GroupNotify>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_GroupRemove: return (Packet)MemoryPackSerializer.Deserialize<C.GroupRemove>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_GroupRequest: return (Packet)MemoryPackSerializer.Deserialize<C.GroupRequest>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_GroupResponse: return (Packet)MemoryPackSerializer.Deserialize<C.GroupResponse>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_GroupSwitch: return (Packet)MemoryPackSerializer.Deserialize<C.GroupSwitch>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_GuildColour: return (Packet)MemoryPackSerializer.Deserialize<C.GuildColour>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_GuildCreate: return (Packet)MemoryPackSerializer.Deserialize<C.GuildCreate>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_GuildEditMember: return (Packet)MemoryPackSerializer.Deserialize<C.GuildEditMember>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_GuildEditNotice: return (Packet)MemoryPackSerializer.Deserialize<C.GuildEditNotice>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_GuildFlag: return (Packet)MemoryPackSerializer.Deserialize<C.GuildFlag>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_GuildIncreaseMember: return (Packet)MemoryPackSerializer.Deserialize<C.GuildIncreaseMember>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_GuildIncreaseStorage: return (Packet)MemoryPackSerializer.Deserialize<C.GuildIncreaseStorage>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_GuildInviteMember: return (Packet)MemoryPackSerializer.Deserialize<C.GuildInviteMember>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_GuildKickMember: return (Packet)MemoryPackSerializer.Deserialize<C.GuildKickMember>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_GuildRepairCastleGates: return (Packet)MemoryPackSerializer.Deserialize<C.GuildRepairCastleGates>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_GuildRepairCastleGuards: return (Packet)MemoryPackSerializer.Deserialize<C.GuildRepairCastleGuards>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_GuildRequestConquest: return (Packet)MemoryPackSerializer.Deserialize<C.GuildRequestConquest>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_GuildResponse: return (Packet)MemoryPackSerializer.Deserialize<C.GuildResponse>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_GuildTax: return (Packet)MemoryPackSerializer.Deserialize<C.GuildTax>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_GuildToggleCastleGates: return (Packet)MemoryPackSerializer.Deserialize<C.GuildToggleCastleGates>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_GuildWar: return (Packet)MemoryPackSerializer.Deserialize<C.GuildWar>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_HairChange: return (Packet)MemoryPackSerializer.Deserialize<C.HairChange>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_Harvest: return (Packet)MemoryPackSerializer.Deserialize<C.Harvest>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_HelmetToggle: return (Packet)MemoryPackSerializer.Deserialize<C.HelmetToggle>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_Hermit: return (Packet)MemoryPackSerializer.Deserialize<C.Hermit>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_IncreaseDiscipline: return (Packet)MemoryPackSerializer.Deserialize<C.IncreaseDiscipline>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_Inspect: return (Packet)MemoryPackSerializer.Deserialize<C.Inspect>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_ItemDelete: return (Packet)MemoryPackSerializer.Deserialize<C.ItemDelete>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_ItemDrop: return (Packet)MemoryPackSerializer.Deserialize<C.ItemDrop>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_ItemLock: return (Packet)MemoryPackSerializer.Deserialize<C.ItemLock>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_ItemMove: return (Packet)MemoryPackSerializer.Deserialize<C.ItemMove>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_ItemSort: return (Packet)MemoryPackSerializer.Deserialize<C.ItemSort>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_ItemSplit: return (Packet)MemoryPackSerializer.Deserialize<C.ItemSplit>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_ItemUse: return (Packet)MemoryPackSerializer.Deserialize<C.ItemUse>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_JoinInstance: return (Packet)MemoryPackSerializer.Deserialize<C.JoinInstance>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_JoinStarterGuild: return (Packet)MemoryPackSerializer.Deserialize<C.JoinStarterGuild>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_Login: return (Packet)MemoryPackSerializer.Deserialize<C.Login>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_Logout: return (Packet)MemoryPackSerializer.Deserialize<C.Logout>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_LootBoxConfirmSelection: return (Packet)MemoryPackSerializer.Deserialize<C.LootBoxConfirmSelection>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_LootBoxOpen: return (Packet)MemoryPackSerializer.Deserialize<C.LootBoxOpen>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_LootBoxReroll: return (Packet)MemoryPackSerializer.Deserialize<C.LootBoxReroll>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_LootBoxReveal: return (Packet)MemoryPackSerializer.Deserialize<C.LootBoxReveal>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_LootBoxTakeItems: return (Packet)MemoryPackSerializer.Deserialize<C.LootBoxTakeItems>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_Magic: return (Packet)MemoryPackSerializer.Deserialize<C.Magic>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_MagicKey: return (Packet)MemoryPackSerializer.Deserialize<C.MagicKey>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_MagicToggle: return (Packet)MemoryPackSerializer.Deserialize<C.MagicToggle>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_MailDelete: return (Packet)MemoryPackSerializer.Deserialize<C.MailDelete>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_MailGetItem: return (Packet)MemoryPackSerializer.Deserialize<C.MailGetItem>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_MailOpened: return (Packet)MemoryPackSerializer.Deserialize<C.MailOpened>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_MailSend: return (Packet)MemoryPackSerializer.Deserialize<C.MailSend>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_MarketPlaceBuy: return (Packet)MemoryPackSerializer.Deserialize<C.MarketPlaceBuy>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_MarketPlaceCancelConsign: return (Packet)MemoryPackSerializer.Deserialize<C.MarketPlaceCancelConsign>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_MarketPlaceConsign: return (Packet)MemoryPackSerializer.Deserialize<C.MarketPlaceConsign>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_MarketPlaceHistory: return (Packet)MemoryPackSerializer.Deserialize<C.MarketPlaceHistory>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_MarketPlaceSearch: return (Packet)MemoryPackSerializer.Deserialize<C.MarketPlaceSearch>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_MarketPlaceSearchIndex: return (Packet)MemoryPackSerializer.Deserialize<C.MarketPlaceSearchIndex>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_MarketPlaceStoreBuy: return (Packet)MemoryPackSerializer.Deserialize<C.MarketPlaceStoreBuy>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_MarriageMakeRing: return (Packet)MemoryPackSerializer.Deserialize<C.MarriageMakeRing>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_MarriageResponse: return (Packet)MemoryPackSerializer.Deserialize<C.MarriageResponse>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_MarriageTeleport: return (Packet)MemoryPackSerializer.Deserialize<C.MarriageTeleport>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_MilestoneActive: return (Packet)MemoryPackSerializer.Deserialize<C.MilestoneActive>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_MilestoneClaim: return (Packet)MemoryPackSerializer.Deserialize<C.MilestoneClaim>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_MilestoneNotify: return (Packet)MemoryPackSerializer.Deserialize<C.MilestoneNotify>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_Mining: return (Packet)MemoryPackSerializer.Deserialize<C.Mining>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_Mount: return (Packet)MemoryPackSerializer.Deserialize<C.Mount>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_Move: return (Packet)MemoryPackSerializer.Deserialize<C.Move>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_NPCAccessoryLevelUp: return (Packet)MemoryPackSerializer.Deserialize<C.NPCAccessoryLevelUp>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_NPCAccessoryRefine: return (Packet)MemoryPackSerializer.Deserialize<C.NPCAccessoryRefine>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_NPCAccessoryReset: return (Packet)MemoryPackSerializer.Deserialize<C.NPCAccessoryReset>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_NPCAccessoryUpgrade: return (Packet)MemoryPackSerializer.Deserialize<C.NPCAccessoryUpgrade>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_NPCButton: return (Packet)MemoryPackSerializer.Deserialize<C.NPCButton>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_NPCBuy: return (Packet)MemoryPackSerializer.Deserialize<C.NPCBuy>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_NPCCall: return (Packet)MemoryPackSerializer.Deserialize<C.NPCCall>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_NPCClose: return (Packet)MemoryPackSerializer.Deserialize<C.NPCClose>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_NPCFragment: return (Packet)MemoryPackSerializer.Deserialize<C.NPCFragment>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_NPCMasterRefine: return (Packet)MemoryPackSerializer.Deserialize<C.NPCMasterRefine>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_NPCMasterRefineEvaluate: return (Packet)MemoryPackSerializer.Deserialize<C.NPCMasterRefineEvaluate>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_NPCRefine: return (Packet)MemoryPackSerializer.Deserialize<C.NPCRefine>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_NPCRefineRetrieve: return (Packet)MemoryPackSerializer.Deserialize<C.NPCRefineRetrieve>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_NPCRefinementStone: return (Packet)MemoryPackSerializer.Deserialize<C.NPCRefinementStone>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_NPCRepair: return (Packet)MemoryPackSerializer.Deserialize<C.NPCRepair>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_NPCRoll: return (Packet)MemoryPackSerializer.Deserialize<C.NPCRoll>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_NPCRollResult: return (Packet)MemoryPackSerializer.Deserialize<C.NPCRollResult>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_NPCSell: return (Packet)MemoryPackSerializer.Deserialize<C.NPCSell>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_NPCSocketCombine: return (Packet)MemoryPackSerializer.Deserialize<C.NPCSocketCombine>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_NPCSocketItem: return (Packet)MemoryPackSerializer.Deserialize<C.NPCSocketItem>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_NPCWeaponCraft: return (Packet)MemoryPackSerializer.Deserialize<C.NPCWeaponCraft>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_NameChange: return (Packet)MemoryPackSerializer.Deserialize<C.NameChange>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_NewAccount: return (Packet)MemoryPackSerializer.Deserialize<C.NewAccount>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_NewCharacter: return (Packet)MemoryPackSerializer.Deserialize<C.NewCharacter>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_ObservableSwitch: return (Packet)MemoryPackSerializer.Deserialize<C.ObservableSwitch>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_ObserverRequest: return (Packet)MemoryPackSerializer.Deserialize<C.ObserverRequest>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_PickUp: return (Packet)MemoryPackSerializer.Deserialize<C.PickUp>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_QuestAbandon: return (Packet)MemoryPackSerializer.Deserialize<C.QuestAbandon>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_QuestAccept: return (Packet)MemoryPackSerializer.Deserialize<C.QuestAccept>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_QuestComplete: return (Packet)MemoryPackSerializer.Deserialize<C.QuestComplete>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_QuestTrack: return (Packet)MemoryPackSerializer.Deserialize<C.QuestTrack>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_RangeAttack: return (Packet)MemoryPackSerializer.Deserialize<C.RangeAttack>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_RankRequest: return (Packet)MemoryPackSerializer.Deserialize<C.RankRequest>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_RankSearch: return (Packet)MemoryPackSerializer.Deserialize<C.RankSearch>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_RequestActivationKey: return (Packet)MemoryPackSerializer.Deserialize<C.RequestActivationKey>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_RequestPasswordReset: return (Packet)MemoryPackSerializer.Deserialize<C.RequestPasswordReset>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_ResetPassword: return (Packet)MemoryPackSerializer.Deserialize<C.ResetPassword>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_SelectLanguage: return (Packet)MemoryPackSerializer.Deserialize<C.SelectLanguage>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_SendCompanionFilters: return (Packet)MemoryPackSerializer.Deserialize<C.SendCompanionFilters>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_StartGame: return (Packet)MemoryPackSerializer.Deserialize<C.StartGame>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_Taming: return (Packet)MemoryPackSerializer.Deserialize<C.Taming>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_TamingSuccess: return (Packet)MemoryPackSerializer.Deserialize<C.TamingSuccess>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_TeleportRing: return (Packet)MemoryPackSerializer.Deserialize<C.TeleportRing>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_TownRevive: return (Packet)MemoryPackSerializer.Deserialize<C.TownRevive>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_TradeAddGold: return (Packet)MemoryPackSerializer.Deserialize<C.TradeAddGold>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_TradeAddItem: return (Packet)MemoryPackSerializer.Deserialize<C.TradeAddItem>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_TradeClose: return (Packet)MemoryPackSerializer.Deserialize<C.TradeClose>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_TradeConfirm: return (Packet)MemoryPackSerializer.Deserialize<C.TradeConfirm>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_TradeRequest: return (Packet)MemoryPackSerializer.Deserialize<C.TradeRequest>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_TradeRequestResponse: return (Packet)MemoryPackSerializer.Deserialize<C.TradeRequestResponse>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.C_Turn: return (Packet)MemoryPackSerializer.Deserialize<C.Turn>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_Activation: return (Packet)MemoryPackSerializer.Deserialize<S.Activation>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_AutoPathChanged: return (Packet)MemoryPackSerializer.Deserialize<S.AutoPathChanged>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_BlockAdd: return (Packet)MemoryPackSerializer.Deserialize<S.BlockAdd>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_BlockRemove: return (Packet)MemoryPackSerializer.Deserialize<S.BlockRemove>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_BuffAdd: return (Packet)MemoryPackSerializer.Deserialize<S.BuffAdd>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_BuffChanged: return (Packet)MemoryPackSerializer.Deserialize<S.BuffChanged>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_BuffPaused: return (Packet)MemoryPackSerializer.Deserialize<S.BuffPaused>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_BuffRemove: return (Packet)MemoryPackSerializer.Deserialize<S.BuffRemove>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_BuffTime: return (Packet)MemoryPackSerializer.Deserialize<S.BuffTime>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_BundleClose: return (Packet)MemoryPackSerializer.Deserialize<S.BundleClose>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_BundleOpen: return (Packet)MemoryPackSerializer.Deserialize<S.BundleOpen>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ChangeAttackMode: return (Packet)MemoryPackSerializer.Deserialize<S.ChangeAttackMode>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ChangePassword: return (Packet)MemoryPackSerializer.Deserialize<S.ChangePassword>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ChangePetMode: return (Packet)MemoryPackSerializer.Deserialize<S.ChangePetMode>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_Chat: return (Packet)MemoryPackSerializer.Deserialize<S.Chat>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_CombatTime: return (Packet)MemoryPackSerializer.Deserialize<S.CombatTime>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_CompanionAdopt: return (Packet)MemoryPackSerializer.Deserialize<S.CompanionAdopt>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_CompanionItemsGained: return (Packet)MemoryPackSerializer.Deserialize<S.CompanionItemsGained>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_CompanionRelease: return (Packet)MemoryPackSerializer.Deserialize<S.CompanionRelease>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_CompanionRetrieve: return (Packet)MemoryPackSerializer.Deserialize<S.CompanionRetrieve>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_CompanionShapeUpdate: return (Packet)MemoryPackSerializer.Deserialize<S.CompanionShapeUpdate>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_CompanionSkillUpdate: return (Packet)MemoryPackSerializer.Deserialize<S.CompanionSkillUpdate>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_CompanionStore: return (Packet)MemoryPackSerializer.Deserialize<S.CompanionStore>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_CompanionUnlock: return (Packet)MemoryPackSerializer.Deserialize<S.CompanionUnlock>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_CompanionUpdate: return (Packet)MemoryPackSerializer.Deserialize<S.CompanionUpdate>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_CompanionWeightUpdate: return (Packet)MemoryPackSerializer.Deserialize<S.CompanionWeightUpdate>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_CraftingEnded: return (Packet)MemoryPackSerializer.Deserialize<S.CraftingEnded>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_CraftingStarted: return (Packet)MemoryPackSerializer.Deserialize<S.CraftingStarted>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_CraftingState: return (Packet)MemoryPackSerializer.Deserialize<S.CraftingState>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_CurrencyChanged: return (Packet)MemoryPackSerializer.Deserialize<S.CurrencyChanged>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_DataObjectHealthMana: return (Packet)MemoryPackSerializer.Deserialize<S.DataObjectHealthMana>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_DataObjectItem: return (Packet)MemoryPackSerializer.Deserialize<S.DataObjectItem>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_DataObjectLocation: return (Packet)MemoryPackSerializer.Deserialize<S.DataObjectLocation>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_DataObjectMaxHealthMana: return (Packet)MemoryPackSerializer.Deserialize<S.DataObjectMaxHealthMana>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_DataObjectMonster: return (Packet)MemoryPackSerializer.Deserialize<S.DataObjectMonster>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_DataObjectPlayer: return (Packet)MemoryPackSerializer.Deserialize<S.DataObjectPlayer>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_DataObjectRemove: return (Packet)MemoryPackSerializer.Deserialize<S.DataObjectRemove>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_DayChanged: return (Packet)MemoryPackSerializer.Deserialize<S.DayChanged>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_DeleteCharacter: return (Packet)MemoryPackSerializer.Deserialize<S.DeleteCharacter>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_DisciplineExperienceChanged: return (Packet)MemoryPackSerializer.Deserialize<S.DisciplineExperienceChanged>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_DisciplineUpdate: return (Packet)MemoryPackSerializer.Deserialize<S.DisciplineUpdate>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_FishingStats: return (Packet)MemoryPackSerializer.Deserialize<S.FishingStats>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_FocusChanged: return (Packet)MemoryPackSerializer.Deserialize<S.FocusChanged>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_FortuneUpdate: return (Packet)MemoryPackSerializer.Deserialize<S.FortuneUpdate>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_FriendAdd: return (Packet)MemoryPackSerializer.Deserialize<S.FriendAdd>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_FriendRemove: return (Packet)MemoryPackSerializer.Deserialize<S.FriendRemove>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_FriendUpdate: return (Packet)MemoryPackSerializer.Deserialize<S.FriendUpdate>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GainedExperience: return (Packet)MemoryPackSerializer.Deserialize<S.GainedExperience>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GameLogout: return (Packet)MemoryPackSerializer.Deserialize<S.GameLogout>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GameStoreData: return (Packet)MemoryPackSerializer.Deserialize<S.GameStoreData>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GameStoreFavouriteChanged: return (Packet)MemoryPackSerializer.Deserialize<S.GameStoreFavouriteChanged>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GameStoreGift: return (Packet)MemoryPackSerializer.Deserialize<S.GameStoreGift>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GameStoreTopItems: return (Packet)MemoryPackSerializer.Deserialize<S.GameStoreTopItems>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GroupInvite: return (Packet)MemoryPackSerializer.Deserialize<S.GroupInvite>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GroupLFG: return (Packet)MemoryPackSerializer.Deserialize<S.GroupLFG>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GroupLootResult: return (Packet)MemoryPackSerializer.Deserialize<S.GroupLootResult>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GroupLootUpdate: return (Packet)MemoryPackSerializer.Deserialize<S.GroupLootUpdate>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GroupLootVotePrompt: return (Packet)MemoryPackSerializer.Deserialize<S.GroupLootVotePrompt>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GroupMember: return (Packet)MemoryPackSerializer.Deserialize<S.GroupMember>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GroupRemove: return (Packet)MemoryPackSerializer.Deserialize<S.GroupRemove>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GroupRequest: return (Packet)MemoryPackSerializer.Deserialize<S.GroupRequest>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GroupSwitch: return (Packet)MemoryPackSerializer.Deserialize<S.GroupSwitch>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GroupUpdate: return (Packet)MemoryPackSerializer.Deserialize<S.GroupUpdate>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GuildCastleInfo: return (Packet)MemoryPackSerializer.Deserialize<S.GuildCastleInfo>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GuildChanged: return (Packet)MemoryPackSerializer.Deserialize<S.GuildChanged>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GuildConquestDate: return (Packet)MemoryPackSerializer.Deserialize<S.GuildConquestDate>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GuildConquestFinished: return (Packet)MemoryPackSerializer.Deserialize<S.GuildConquestFinished>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GuildConquestStarted: return (Packet)MemoryPackSerializer.Deserialize<S.GuildConquestStarted>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GuildCreate: return (Packet)MemoryPackSerializer.Deserialize<S.GuildCreate>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GuildDayReset: return (Packet)MemoryPackSerializer.Deserialize<S.GuildDayReset>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GuildFundsChanged: return (Packet)MemoryPackSerializer.Deserialize<S.GuildFundsChanged>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GuildGetItem: return (Packet)MemoryPackSerializer.Deserialize<S.GuildGetItem>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GuildIncreaseMember: return (Packet)MemoryPackSerializer.Deserialize<S.GuildIncreaseMember>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GuildIncreaseStorage: return (Packet)MemoryPackSerializer.Deserialize<S.GuildIncreaseStorage>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GuildInfo: return (Packet)MemoryPackSerializer.Deserialize<S.GuildInfo>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GuildInvite: return (Packet)MemoryPackSerializer.Deserialize<S.GuildInvite>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GuildInviteMember: return (Packet)MemoryPackSerializer.Deserialize<S.GuildInviteMember>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GuildKick: return (Packet)MemoryPackSerializer.Deserialize<S.GuildKick>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GuildMemberContribution: return (Packet)MemoryPackSerializer.Deserialize<S.GuildMemberContribution>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GuildMemberOffline: return (Packet)MemoryPackSerializer.Deserialize<S.GuildMemberOffline>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GuildMemberOnline: return (Packet)MemoryPackSerializer.Deserialize<S.GuildMemberOnline>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GuildNewItem: return (Packet)MemoryPackSerializer.Deserialize<S.GuildNewItem>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GuildNoticeChanged: return (Packet)MemoryPackSerializer.Deserialize<S.GuildNoticeChanged>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GuildStats: return (Packet)MemoryPackSerializer.Deserialize<S.GuildStats>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GuildTax: return (Packet)MemoryPackSerializer.Deserialize<S.GuildTax>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GuildUpdate: return (Packet)MemoryPackSerializer.Deserialize<S.GuildUpdate>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GuildWar: return (Packet)MemoryPackSerializer.Deserialize<S.GuildWar>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GuildWarFinished: return (Packet)MemoryPackSerializer.Deserialize<S.GuildWarFinished>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_GuildWarStarted: return (Packet)MemoryPackSerializer.Deserialize<S.GuildWarStarted>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_HealthChanged: return (Packet)MemoryPackSerializer.Deserialize<S.HealthChanged>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_HelmetToggle: return (Packet)MemoryPackSerializer.Deserialize<S.HelmetToggle>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_InformMaxExperience: return (Packet)MemoryPackSerializer.Deserialize<S.InformMaxExperience>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_Inspect: return (Packet)MemoryPackSerializer.Deserialize<S.Inspect>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ItemAcessoryRefined: return (Packet)MemoryPackSerializer.Deserialize<S.ItemAcessoryRefined>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ItemChanged: return (Packet)MemoryPackSerializer.Deserialize<S.ItemChanged>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ItemDelete: return (Packet)MemoryPackSerializer.Deserialize<S.ItemDelete>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ItemDurability: return (Packet)MemoryPackSerializer.Deserialize<S.ItemDurability>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ItemExperience: return (Packet)MemoryPackSerializer.Deserialize<S.ItemExperience>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ItemLock: return (Packet)MemoryPackSerializer.Deserialize<S.ItemLock>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ItemMove: return (Packet)MemoryPackSerializer.Deserialize<S.ItemMove>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ItemSort: return (Packet)MemoryPackSerializer.Deserialize<S.ItemSort>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ItemSplit: return (Packet)MemoryPackSerializer.Deserialize<S.ItemSplit>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ItemStatsChanged: return (Packet)MemoryPackSerializer.Deserialize<S.ItemStatsChanged>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ItemStatsRefreshed: return (Packet)MemoryPackSerializer.Deserialize<S.ItemStatsRefreshed>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ItemUseDelay: return (Packet)MemoryPackSerializer.Deserialize<S.ItemUseDelay>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ItemsChanged: return (Packet)MemoryPackSerializer.Deserialize<S.ItemsChanged>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ItemsGained: return (Packet)MemoryPackSerializer.Deserialize<S.ItemsGained>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_JoinInstance: return (Packet)MemoryPackSerializer.Deserialize<S.JoinInstance>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_LevelChanged: return (Packet)MemoryPackSerializer.Deserialize<S.LevelChanged>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_Login: return (Packet)MemoryPackSerializer.Deserialize<S.Login>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_LootBoxClose: return (Packet)MemoryPackSerializer.Deserialize<S.LootBoxClose>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_LootBoxOpen: return (Packet)MemoryPackSerializer.Deserialize<S.LootBoxOpen>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_MagicCooldown: return (Packet)MemoryPackSerializer.Deserialize<S.MagicCooldown>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_MagicLeveled: return (Packet)MemoryPackSerializer.Deserialize<S.MagicLeveled>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_MagicToggle: return (Packet)MemoryPackSerializer.Deserialize<S.MagicToggle>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_MailDelete: return (Packet)MemoryPackSerializer.Deserialize<S.MailDelete>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_MailItemDelete: return (Packet)MemoryPackSerializer.Deserialize<S.MailItemDelete>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_MailList: return (Packet)MemoryPackSerializer.Deserialize<S.MailList>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_MailNew: return (Packet)MemoryPackSerializer.Deserialize<S.MailNew>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_MailSend: return (Packet)MemoryPackSerializer.Deserialize<S.MailSend>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ManaChanged: return (Packet)MemoryPackSerializer.Deserialize<S.ManaChanged>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_MapChanged: return (Packet)MemoryPackSerializer.Deserialize<S.MapChanged>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_MapEffect: return (Packet)MemoryPackSerializer.Deserialize<S.MapEffect>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_MarketPlaceBuy: return (Packet)MemoryPackSerializer.Deserialize<S.MarketPlaceBuy>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_MarketPlaceConsign: return (Packet)MemoryPackSerializer.Deserialize<S.MarketPlaceConsign>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_MarketPlaceConsignChanged: return (Packet)MemoryPackSerializer.Deserialize<S.MarketPlaceConsignChanged>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_MarketPlaceHistory: return (Packet)MemoryPackSerializer.Deserialize<S.MarketPlaceHistory>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_MarketPlaceSearch: return (Packet)MemoryPackSerializer.Deserialize<S.MarketPlaceSearch>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_MarketPlaceSearchCount: return (Packet)MemoryPackSerializer.Deserialize<S.MarketPlaceSearchCount>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_MarketPlaceSearchIndex: return (Packet)MemoryPackSerializer.Deserialize<S.MarketPlaceSearchIndex>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_MarketPlaceStoreBuy: return (Packet)MemoryPackSerializer.Deserialize<S.MarketPlaceStoreBuy>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_MarriageInfo: return (Packet)MemoryPackSerializer.Deserialize<S.MarriageInfo>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_MarriageInvite: return (Packet)MemoryPackSerializer.Deserialize<S.MarriageInvite>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_MarriageMakeRing: return (Packet)MemoryPackSerializer.Deserialize<S.MarriageMakeRing>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_MarriageOnlineChanged: return (Packet)MemoryPackSerializer.Deserialize<S.MarriageOnlineChanged>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_MarriageRemoveRing: return (Packet)MemoryPackSerializer.Deserialize<S.MarriageRemoveRing>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_MilestoneEarned: return (Packet)MemoryPackSerializer.Deserialize<S.MilestoneEarned>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_MountFailed: return (Packet)MemoryPackSerializer.Deserialize<S.MountFailed>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_NPCAccessoryLevelUp: return (Packet)MemoryPackSerializer.Deserialize<S.NPCAccessoryLevelUp>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_NPCAccessoryRefine: return (Packet)MemoryPackSerializer.Deserialize<S.NPCAccessoryRefine>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_NPCAccessoryUpgrade: return (Packet)MemoryPackSerializer.Deserialize<S.NPCAccessoryUpgrade>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_NPCClose: return (Packet)MemoryPackSerializer.Deserialize<S.NPCClose>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_NPCMasterRefine: return (Packet)MemoryPackSerializer.Deserialize<S.NPCMasterRefine>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_NPCRefine: return (Packet)MemoryPackSerializer.Deserialize<S.NPCRefine>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_NPCRefineRetrieve: return (Packet)MemoryPackSerializer.Deserialize<S.NPCRefineRetrieve>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_NPCRefinementStone: return (Packet)MemoryPackSerializer.Deserialize<S.NPCRefinementStone>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_NPCRepair: return (Packet)MemoryPackSerializer.Deserialize<S.NPCRepair>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_NPCResponse: return (Packet)MemoryPackSerializer.Deserialize<S.NPCResponse>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_NPCRoll: return (Packet)MemoryPackSerializer.Deserialize<S.NPCRoll>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_NPCSocketCombine: return (Packet)MemoryPackSerializer.Deserialize<S.NPCSocketCombine>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_NPCSocketItem: return (Packet)MemoryPackSerializer.Deserialize<S.NPCSocketItem>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_NPCWeaponCraft: return (Packet)MemoryPackSerializer.Deserialize<S.NPCWeaponCraft>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_NewAccount: return (Packet)MemoryPackSerializer.Deserialize<S.NewAccount>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_NewCharacter: return (Packet)MemoryPackSerializer.Deserialize<S.NewCharacter>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_NewMagic: return (Packet)MemoryPackSerializer.Deserialize<S.NewMagic>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObjectAttack: return (Packet)MemoryPackSerializer.Deserialize<S.ObjectAttack>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObjectBuffAdd: return (Packet)MemoryPackSerializer.Deserialize<S.ObjectBuffAdd>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObjectBuffRemove: return (Packet)MemoryPackSerializer.Deserialize<S.ObjectBuffRemove>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObjectDash: return (Packet)MemoryPackSerializer.Deserialize<S.ObjectDash>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObjectDied: return (Packet)MemoryPackSerializer.Deserialize<S.ObjectDied>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObjectEffect: return (Packet)MemoryPackSerializer.Deserialize<S.ObjectEffect>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObjectFishing: return (Packet)MemoryPackSerializer.Deserialize<S.ObjectFishing>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObjectHarvest: return (Packet)MemoryPackSerializer.Deserialize<S.ObjectHarvest>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObjectHarvested: return (Packet)MemoryPackSerializer.Deserialize<S.ObjectHarvested>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObjectHide: return (Packet)MemoryPackSerializer.Deserialize<S.ObjectHide>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObjectIdle: return (Packet)MemoryPackSerializer.Deserialize<S.ObjectIdle>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObjectItem: return (Packet)MemoryPackSerializer.Deserialize<S.ObjectItem>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObjectLeveled: return (Packet)MemoryPackSerializer.Deserialize<S.ObjectLeveled>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObjectMagic: return (Packet)MemoryPackSerializer.Deserialize<S.ObjectMagic>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObjectMining: return (Packet)MemoryPackSerializer.Deserialize<S.ObjectMining>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObjectMonster: return (Packet)MemoryPackSerializer.Deserialize<S.ObjectMonster>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObjectMount: return (Packet)MemoryPackSerializer.Deserialize<S.ObjectMount>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObjectMove: return (Packet)MemoryPackSerializer.Deserialize<S.ObjectMove>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObjectNPC: return (Packet)MemoryPackSerializer.Deserialize<S.ObjectNPC>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObjectNameColour: return (Packet)MemoryPackSerializer.Deserialize<S.ObjectNameColour>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObjectPetOwnerChanged: return (Packet)MemoryPackSerializer.Deserialize<S.ObjectPetOwnerChanged>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObjectPlayer: return (Packet)MemoryPackSerializer.Deserialize<S.ObjectPlayer>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObjectPoison: return (Packet)MemoryPackSerializer.Deserialize<S.ObjectPoison>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObjectProjectile: return (Packet)MemoryPackSerializer.Deserialize<S.ObjectProjectile>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObjectPushed: return (Packet)MemoryPackSerializer.Deserialize<S.ObjectPushed>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObjectRangeAttack: return (Packet)MemoryPackSerializer.Deserialize<S.ObjectRangeAttack>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObjectRemove: return (Packet)MemoryPackSerializer.Deserialize<S.ObjectRemove>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObjectRevive: return (Packet)MemoryPackSerializer.Deserialize<S.ObjectRevive>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObjectShow: return (Packet)MemoryPackSerializer.Deserialize<S.ObjectShow>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObjectSpell: return (Packet)MemoryPackSerializer.Deserialize<S.ObjectSpell>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObjectSpellChanged: return (Packet)MemoryPackSerializer.Deserialize<S.ObjectSpellChanged>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObjectStats: return (Packet)MemoryPackSerializer.Deserialize<S.ObjectStats>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObjectStruck: return (Packet)MemoryPackSerializer.Deserialize<S.ObjectStruck>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObjectTaming: return (Packet)MemoryPackSerializer.Deserialize<S.ObjectTaming>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObjectTurn: return (Packet)MemoryPackSerializer.Deserialize<S.ObjectTurn>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ObservableSwitch: return (Packet)MemoryPackSerializer.Deserialize<S.ObservableSwitch>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_PlayerChangeUpdate: return (Packet)MemoryPackSerializer.Deserialize<S.PlayerChangeUpdate>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_PlayerUpdate: return (Packet)MemoryPackSerializer.Deserialize<S.PlayerUpdate>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_QuestCancelled: return (Packet)MemoryPackSerializer.Deserialize<S.QuestCancelled>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_QuestChanged: return (Packet)MemoryPackSerializer.Deserialize<S.QuestChanged>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_RankSearch: return (Packet)MemoryPackSerializer.Deserialize<S.RankSearch>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_Rankings: return (Packet)MemoryPackSerializer.Deserialize<S.Rankings>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_RefineList: return (Packet)MemoryPackSerializer.Deserialize<S.RefineList>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_RequestActivationKey: return (Packet)MemoryPackSerializer.Deserialize<S.RequestActivationKey>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_RequestPasswordReset: return (Packet)MemoryPackSerializer.Deserialize<S.RequestPasswordReset>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ResetPassword: return (Packet)MemoryPackSerializer.Deserialize<S.ResetPassword>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_ReviveTimers: return (Packet)MemoryPackSerializer.Deserialize<S.ReviveTimers>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_SafeZoneChanged: return (Packet)MemoryPackSerializer.Deserialize<S.SafeZoneChanged>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_SelectLogout: return (Packet)MemoryPackSerializer.Deserialize<S.SelectLogout>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_SendCompanionFilters: return (Packet)MemoryPackSerializer.Deserialize<S.SendCompanionFilters>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_SetTimer: return (Packet)MemoryPackSerializer.Deserialize<S.SetTimer>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_StartGame: return (Packet)MemoryPackSerializer.Deserialize<S.StartGame>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_StartObserver: return (Packet)MemoryPackSerializer.Deserialize<S.StartObserver>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_StatsUpdate: return (Packet)MemoryPackSerializer.Deserialize<S.StatsUpdate>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_StorageSize: return (Packet)MemoryPackSerializer.Deserialize<S.StorageSize>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_TimeOfDayChanged: return (Packet)MemoryPackSerializer.Deserialize<S.TimeOfDayChanged>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_TradeAddGold: return (Packet)MemoryPackSerializer.Deserialize<S.TradeAddGold>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_TradeAddItem: return (Packet)MemoryPackSerializer.Deserialize<S.TradeAddItem>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_TradeClose: return (Packet)MemoryPackSerializer.Deserialize<S.TradeClose>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_TradeGoldAdded: return (Packet)MemoryPackSerializer.Deserialize<S.TradeGoldAdded>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_TradeItemAdded: return (Packet)MemoryPackSerializer.Deserialize<S.TradeItemAdded>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_TradeOpen: return (Packet)MemoryPackSerializer.Deserialize<S.TradeOpen>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_TradeRequest: return (Packet)MemoryPackSerializer.Deserialize<S.TradeRequest>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_TradeUnlock: return (Packet)MemoryPackSerializer.Deserialize<S.TradeUnlock>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_UserLocation: return (Packet)MemoryPackSerializer.Deserialize<S.UserLocation>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_UserMilestones: return (Packet)MemoryPackSerializer.Deserialize<S.UserMilestones>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                case PacketOpcode.S_WeightUpdate: return (Packet)MemoryPackSerializer.Deserialize<S.WeightUpdate>(payload) ?? throw new InvalidDataException($"Null payload deserialized for opcode {opcode}.");
                default: throw new InvalidDataException($"Unknown packet opcode: {opcode}");
            }
        }
    }
}
