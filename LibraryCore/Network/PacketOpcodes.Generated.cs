namespace Library.Network.GeneralPackets
{
    public sealed partial class CheckVersion
    {
        public override PacketOpcode Opcode => PacketOpcode.G_CheckVersion;
    }
    public sealed partial class Connected
    {
        public override PacketOpcode Opcode => PacketOpcode.G_Connected;
    }
    public sealed partial class Disconnect
    {
        public override PacketOpcode Opcode => PacketOpcode.G_Disconnect;
    }
    public sealed partial class GoodVersion
    {
        public override PacketOpcode Opcode => PacketOpcode.G_GoodVersion;
    }
    public sealed partial class Ping
    {
        public override PacketOpcode Opcode => PacketOpcode.G_Ping;
    }
    public sealed partial class PingResponse
    {
        public override PacketOpcode Opcode => PacketOpcode.G_PingResponse;
    }
    public sealed partial class Version
    {
        public override PacketOpcode Opcode => PacketOpcode.G_Version;
    }
}

namespace Library.Network.ClientPackets
{
    public sealed partial class Activation
    {
        public override PacketOpcode Opcode => PacketOpcode.C_Activation;
    }
    public sealed partial class ArmourDye
    {
        public override PacketOpcode Opcode => PacketOpcode.C_ArmourDye;
    }
    public sealed partial class Attack
    {
        public override PacketOpcode Opcode => PacketOpcode.C_Attack;
    }
    public sealed partial class AutoPathCancel
    {
        public override PacketOpcode Opcode => PacketOpcode.C_AutoPathCancel;
    }
    public sealed partial class AutoPathMoveStarted
    {
        public override PacketOpcode Opcode => PacketOpcode.C_AutoPathMoveStarted;
    }
    public sealed partial class AutoPathStart
    {
        public override PacketOpcode Opcode => PacketOpcode.C_AutoPathStart;
    }
    public sealed partial class AutoPathWaypoint
    {
        public override PacketOpcode Opcode => PacketOpcode.C_AutoPathWaypoint;
    }
    public sealed partial class AutoPotionLinkChanged
    {
        public override PacketOpcode Opcode => PacketOpcode.C_AutoPotionLinkChanged;
    }
    public sealed partial class BeltLinkChanged
    {
        public override PacketOpcode Opcode => PacketOpcode.C_BeltLinkChanged;
    }
    public sealed partial class BlockAdd
    {
        public override PacketOpcode Opcode => PacketOpcode.C_BlockAdd;
    }
    public sealed partial class BlockRemove
    {
        public override PacketOpcode Opcode => PacketOpcode.C_BlockRemove;
    }
    public sealed partial class BundleConfirm
    {
        public override PacketOpcode Opcode => PacketOpcode.C_BundleConfirm;
    }
    public sealed partial class BundleOpen
    {
        public override PacketOpcode Opcode => PacketOpcode.C_BundleOpen;
    }
    public sealed partial class CaptionChange
    {
        public override PacketOpcode Opcode => PacketOpcode.C_CaptionChange;
    }
    public sealed partial class ChangeAttackMode
    {
        public override PacketOpcode Opcode => PacketOpcode.C_ChangeAttackMode;
    }
    public sealed partial class ChangeOnlineState
    {
        public override PacketOpcode Opcode => PacketOpcode.C_ChangeOnlineState;
    }
    public sealed partial class ChangePassword
    {
        public override PacketOpcode Opcode => PacketOpcode.C_ChangePassword;
    }
    public sealed partial class ChangePetMode
    {
        public override PacketOpcode Opcode => PacketOpcode.C_ChangePetMode;
    }
    public sealed partial class Chat
    {
        public override PacketOpcode Opcode => PacketOpcode.C_Chat;
    }
    public sealed partial class CompanionAdopt
    {
        public override PacketOpcode Opcode => PacketOpcode.C_CompanionAdopt;
    }
    public sealed partial class CompanionRelease
    {
        public override PacketOpcode Opcode => PacketOpcode.C_CompanionRelease;
    }
    public sealed partial class CompanionRetrieve
    {
        public override PacketOpcode Opcode => PacketOpcode.C_CompanionRetrieve;
    }
    public sealed partial class CompanionStore
    {
        public override PacketOpcode Opcode => PacketOpcode.C_CompanionStore;
    }
    public sealed partial class CompanionUnlock
    {
        public override PacketOpcode Opcode => PacketOpcode.C_CompanionUnlock;
    }
    public sealed partial class CraftingCancel
    {
        public override PacketOpcode Opcode => PacketOpcode.C_CraftingCancel;
    }
    public sealed partial class CraftingSetFavourite
    {
        public override PacketOpcode Opcode => PacketOpcode.C_CraftingSetFavourite;
    }
    public sealed partial class CraftingStart
    {
        public override PacketOpcode Opcode => PacketOpcode.C_CraftingStart;
    }
    public sealed partial class CurrencyDrop
    {
        public override PacketOpcode Opcode => PacketOpcode.C_CurrencyDrop;
    }
    public sealed partial class DeleteCharacter
    {
        public override PacketOpcode Opcode => PacketOpcode.C_DeleteCharacter;
    }
    public sealed partial class FishingCast
    {
        public override PacketOpcode Opcode => PacketOpcode.C_FishingCast;
    }
    public sealed partial class FortuneCheck
    {
        public override PacketOpcode Opcode => PacketOpcode.C_FortuneCheck;
    }
    public sealed partial class FriendAdd
    {
        public override PacketOpcode Opcode => PacketOpcode.C_FriendAdd;
    }
    public sealed partial class FriendRemove
    {
        public override PacketOpcode Opcode => PacketOpcode.C_FriendRemove;
    }
    public sealed partial class GameGoldRecharge
    {
        public override PacketOpcode Opcode => PacketOpcode.C_GameGoldRecharge;
    }
    public sealed partial class GameStoreFavouriteToggle
    {
        public override PacketOpcode Opcode => PacketOpcode.C_GameStoreFavouriteToggle;
    }
    public sealed partial class GameStoreGift
    {
        public override PacketOpcode Opcode => PacketOpcode.C_GameStoreGift;
    }
    public sealed partial class GenderChange
    {
        public override PacketOpcode Opcode => PacketOpcode.C_GenderChange;
    }
    public sealed partial class GroupInvite
    {
        public override PacketOpcode Opcode => PacketOpcode.C_GroupInvite;
    }
    public sealed partial class GroupLFGUpdate
    {
        public override PacketOpcode Opcode => PacketOpcode.C_GroupLFGUpdate;
    }
    public sealed partial class GroupLootSettings
    {
        public override PacketOpcode Opcode => PacketOpcode.C_GroupLootSettings;
    }
    public sealed partial class GroupLootShare
    {
        public override PacketOpcode Opcode => PacketOpcode.C_GroupLootShare;
    }
    public sealed partial class GroupLootTake
    {
        public override PacketOpcode Opcode => PacketOpcode.C_GroupLootTake;
    }
    public sealed partial class GroupLootVote
    {
        public override PacketOpcode Opcode => PacketOpcode.C_GroupLootVote;
    }
    public sealed partial class GroupNotify
    {
        public override PacketOpcode Opcode => PacketOpcode.C_GroupNotify;
    }
    public sealed partial class GroupRemove
    {
        public override PacketOpcode Opcode => PacketOpcode.C_GroupRemove;
    }
    public sealed partial class GroupRequest
    {
        public override PacketOpcode Opcode => PacketOpcode.C_GroupRequest;
    }
    public sealed partial class GroupResponse
    {
        public override PacketOpcode Opcode => PacketOpcode.C_GroupResponse;
    }
    public sealed partial class GroupSwitch
    {
        public override PacketOpcode Opcode => PacketOpcode.C_GroupSwitch;
    }
    public sealed partial class GuildColour
    {
        public override PacketOpcode Opcode => PacketOpcode.C_GuildColour;
    }
    public sealed partial class GuildCreate
    {
        public override PacketOpcode Opcode => PacketOpcode.C_GuildCreate;
    }
    public sealed partial class GuildEditMember
    {
        public override PacketOpcode Opcode => PacketOpcode.C_GuildEditMember;
    }
    public sealed partial class GuildEditNotice
    {
        public override PacketOpcode Opcode => PacketOpcode.C_GuildEditNotice;
    }
    public sealed partial class GuildFlag
    {
        public override PacketOpcode Opcode => PacketOpcode.C_GuildFlag;
    }
    public sealed partial class GuildIncreaseMember
    {
        public override PacketOpcode Opcode => PacketOpcode.C_GuildIncreaseMember;
    }
    public sealed partial class GuildIncreaseStorage
    {
        public override PacketOpcode Opcode => PacketOpcode.C_GuildIncreaseStorage;
    }
    public sealed partial class GuildInviteMember
    {
        public override PacketOpcode Opcode => PacketOpcode.C_GuildInviteMember;
    }
    public sealed partial class GuildKickMember
    {
        public override PacketOpcode Opcode => PacketOpcode.C_GuildKickMember;
    }
    public sealed partial class GuildRepairCastleGates
    {
        public override PacketOpcode Opcode => PacketOpcode.C_GuildRepairCastleGates;
    }
    public sealed partial class GuildRepairCastleGuards
    {
        public override PacketOpcode Opcode => PacketOpcode.C_GuildRepairCastleGuards;
    }
    public sealed partial class GuildRequestConquest
    {
        public override PacketOpcode Opcode => PacketOpcode.C_GuildRequestConquest;
    }
    public sealed partial class GuildResponse
    {
        public override PacketOpcode Opcode => PacketOpcode.C_GuildResponse;
    }
    public sealed partial class GuildTax
    {
        public override PacketOpcode Opcode => PacketOpcode.C_GuildTax;
    }
    public sealed partial class GuildToggleCastleGates
    {
        public override PacketOpcode Opcode => PacketOpcode.C_GuildToggleCastleGates;
    }
    public sealed partial class GuildWar
    {
        public override PacketOpcode Opcode => PacketOpcode.C_GuildWar;
    }
    public sealed partial class HairChange
    {
        public override PacketOpcode Opcode => PacketOpcode.C_HairChange;
    }
    public sealed partial class Harvest
    {
        public override PacketOpcode Opcode => PacketOpcode.C_Harvest;
    }
    public sealed partial class HelmetToggle
    {
        public override PacketOpcode Opcode => PacketOpcode.C_HelmetToggle;
    }
    public sealed partial class Hermit
    {
        public override PacketOpcode Opcode => PacketOpcode.C_Hermit;
    }
    public sealed partial class IncreaseDiscipline
    {
        public override PacketOpcode Opcode => PacketOpcode.C_IncreaseDiscipline;
    }
    public sealed partial class Inspect
    {
        public override PacketOpcode Opcode => PacketOpcode.C_Inspect;
    }
    public sealed partial class ItemDelete
    {
        public override PacketOpcode Opcode => PacketOpcode.C_ItemDelete;
    }
    public sealed partial class ItemDrop
    {
        public override PacketOpcode Opcode => PacketOpcode.C_ItemDrop;
    }
    public sealed partial class ItemLock
    {
        public override PacketOpcode Opcode => PacketOpcode.C_ItemLock;
    }
    public sealed partial class ItemMove
    {
        public override PacketOpcode Opcode => PacketOpcode.C_ItemMove;
    }
    public sealed partial class ItemSort
    {
        public override PacketOpcode Opcode => PacketOpcode.C_ItemSort;
    }
    public sealed partial class ItemSplit
    {
        public override PacketOpcode Opcode => PacketOpcode.C_ItemSplit;
    }
    public sealed partial class ItemUse
    {
        public override PacketOpcode Opcode => PacketOpcode.C_ItemUse;
    }
    public sealed partial class JoinInstance
    {
        public override PacketOpcode Opcode => PacketOpcode.C_JoinInstance;
    }
    public sealed partial class JoinStarterGuild
    {
        public override PacketOpcode Opcode => PacketOpcode.C_JoinStarterGuild;
    }
    public sealed partial class Login
    {
        public override PacketOpcode Opcode => PacketOpcode.C_Login;
    }
    public sealed partial class Logout
    {
        public override PacketOpcode Opcode => PacketOpcode.C_Logout;
    }
    public sealed partial class LootBoxConfirmSelection
    {
        public override PacketOpcode Opcode => PacketOpcode.C_LootBoxConfirmSelection;
    }
    public sealed partial class LootBoxOpen
    {
        public override PacketOpcode Opcode => PacketOpcode.C_LootBoxOpen;
    }
    public sealed partial class LootBoxReroll
    {
        public override PacketOpcode Opcode => PacketOpcode.C_LootBoxReroll;
    }
    public sealed partial class LootBoxReveal
    {
        public override PacketOpcode Opcode => PacketOpcode.C_LootBoxReveal;
    }
    public sealed partial class LootBoxTakeItems
    {
        public override PacketOpcode Opcode => PacketOpcode.C_LootBoxTakeItems;
    }
    public sealed partial class Magic
    {
        public override PacketOpcode Opcode => PacketOpcode.C_Magic;
    }
    public sealed partial class MagicKey
    {
        public override PacketOpcode Opcode => PacketOpcode.C_MagicKey;
    }
    public sealed partial class MagicToggle
    {
        public override PacketOpcode Opcode => PacketOpcode.C_MagicToggle;
    }
    public sealed partial class MailDelete
    {
        public override PacketOpcode Opcode => PacketOpcode.C_MailDelete;
    }
    public sealed partial class MailGetItem
    {
        public override PacketOpcode Opcode => PacketOpcode.C_MailGetItem;
    }
    public sealed partial class MailOpened
    {
        public override PacketOpcode Opcode => PacketOpcode.C_MailOpened;
    }
    public sealed partial class MailSend
    {
        public override PacketOpcode Opcode => PacketOpcode.C_MailSend;
    }
    public sealed partial class MarketPlaceBuy
    {
        public override PacketOpcode Opcode => PacketOpcode.C_MarketPlaceBuy;
    }
    public sealed partial class MarketPlaceCancelConsign
    {
        public override PacketOpcode Opcode => PacketOpcode.C_MarketPlaceCancelConsign;
    }
    public sealed partial class MarketPlaceConsign
    {
        public override PacketOpcode Opcode => PacketOpcode.C_MarketPlaceConsign;
    }
    public sealed partial class MarketPlaceHistory
    {
        public override PacketOpcode Opcode => PacketOpcode.C_MarketPlaceHistory;
    }
    public sealed partial class MarketPlaceSearch
    {
        public override PacketOpcode Opcode => PacketOpcode.C_MarketPlaceSearch;
    }
    public sealed partial class MarketPlaceSearchIndex
    {
        public override PacketOpcode Opcode => PacketOpcode.C_MarketPlaceSearchIndex;
    }
    public sealed partial class MarketPlaceStoreBuy
    {
        public override PacketOpcode Opcode => PacketOpcode.C_MarketPlaceStoreBuy;
    }
    public sealed partial class MarriageMakeRing
    {
        public override PacketOpcode Opcode => PacketOpcode.C_MarriageMakeRing;
    }
    public sealed partial class MarriageResponse
    {
        public override PacketOpcode Opcode => PacketOpcode.C_MarriageResponse;
    }
    public sealed partial class MarriageTeleport
    {
        public override PacketOpcode Opcode => PacketOpcode.C_MarriageTeleport;
    }
    public sealed partial class MilestoneActive
    {
        public override PacketOpcode Opcode => PacketOpcode.C_MilestoneActive;
    }
    public sealed partial class MilestoneClaim
    {
        public override PacketOpcode Opcode => PacketOpcode.C_MilestoneClaim;
    }
    public sealed partial class MilestoneNotify
    {
        public override PacketOpcode Opcode => PacketOpcode.C_MilestoneNotify;
    }
    public sealed partial class Mining
    {
        public override PacketOpcode Opcode => PacketOpcode.C_Mining;
    }
    public sealed partial class Mount
    {
        public override PacketOpcode Opcode => PacketOpcode.C_Mount;
    }
    public sealed partial class Move
    {
        public override PacketOpcode Opcode => PacketOpcode.C_Move;
    }
    public sealed partial class NPCAccessoryLevelUp
    {
        public override PacketOpcode Opcode => PacketOpcode.C_NPCAccessoryLevelUp;
    }
    public sealed partial class NPCAccessoryRefine
    {
        public override PacketOpcode Opcode => PacketOpcode.C_NPCAccessoryRefine;
    }
    public sealed partial class NPCAccessoryReset
    {
        public override PacketOpcode Opcode => PacketOpcode.C_NPCAccessoryReset;
    }
    public sealed partial class NPCAccessoryUpgrade
    {
        public override PacketOpcode Opcode => PacketOpcode.C_NPCAccessoryUpgrade;
    }
    public sealed partial class NPCButton
    {
        public override PacketOpcode Opcode => PacketOpcode.C_NPCButton;
    }
    public sealed partial class NPCBuy
    {
        public override PacketOpcode Opcode => PacketOpcode.C_NPCBuy;
    }
    public sealed partial class NPCCall
    {
        public override PacketOpcode Opcode => PacketOpcode.C_NPCCall;
    }
    public sealed partial class NPCClose
    {
        public override PacketOpcode Opcode => PacketOpcode.C_NPCClose;
    }
    public sealed partial class NPCFragment
    {
        public override PacketOpcode Opcode => PacketOpcode.C_NPCFragment;
    }
    public sealed partial class NPCMasterRefine
    {
        public override PacketOpcode Opcode => PacketOpcode.C_NPCMasterRefine;
    }
    public sealed partial class NPCMasterRefineEvaluate
    {
        public override PacketOpcode Opcode => PacketOpcode.C_NPCMasterRefineEvaluate;
    }
    public sealed partial class NPCRefine
    {
        public override PacketOpcode Opcode => PacketOpcode.C_NPCRefine;
    }
    public sealed partial class NPCRefineRetrieve
    {
        public override PacketOpcode Opcode => PacketOpcode.C_NPCRefineRetrieve;
    }
    public sealed partial class NPCRefinementStone
    {
        public override PacketOpcode Opcode => PacketOpcode.C_NPCRefinementStone;
    }
    public sealed partial class NPCRepair
    {
        public override PacketOpcode Opcode => PacketOpcode.C_NPCRepair;
    }
    public sealed partial class NPCRoll
    {
        public override PacketOpcode Opcode => PacketOpcode.C_NPCRoll;
    }
    public sealed partial class NPCRollResult
    {
        public override PacketOpcode Opcode => PacketOpcode.C_NPCRollResult;
    }
    public sealed partial class NPCSell
    {
        public override PacketOpcode Opcode => PacketOpcode.C_NPCSell;
    }
    public sealed partial class NPCSocketCombine
    {
        public override PacketOpcode Opcode => PacketOpcode.C_NPCSocketCombine;
    }
    public sealed partial class NPCSocketItem
    {
        public override PacketOpcode Opcode => PacketOpcode.C_NPCSocketItem;
    }
    public sealed partial class NPCWeaponCraft
    {
        public override PacketOpcode Opcode => PacketOpcode.C_NPCWeaponCraft;
    }
    public sealed partial class NameChange
    {
        public override PacketOpcode Opcode => PacketOpcode.C_NameChange;
    }
    public sealed partial class NewAccount
    {
        public override PacketOpcode Opcode => PacketOpcode.C_NewAccount;
    }
    public sealed partial class NewCharacter
    {
        public override PacketOpcode Opcode => PacketOpcode.C_NewCharacter;
    }
    public sealed partial class ObservableSwitch
    {
        public override PacketOpcode Opcode => PacketOpcode.C_ObservableSwitch;
    }
    public sealed partial class ObserverRequest
    {
        public override PacketOpcode Opcode => PacketOpcode.C_ObserverRequest;
    }
    public sealed partial class PickUp
    {
        public override PacketOpcode Opcode => PacketOpcode.C_PickUp;
    }
    public sealed partial class QuestAbandon
    {
        public override PacketOpcode Opcode => PacketOpcode.C_QuestAbandon;
    }
    public sealed partial class QuestAccept
    {
        public override PacketOpcode Opcode => PacketOpcode.C_QuestAccept;
    }
    public sealed partial class QuestComplete
    {
        public override PacketOpcode Opcode => PacketOpcode.C_QuestComplete;
    }
    public sealed partial class QuestTrack
    {
        public override PacketOpcode Opcode => PacketOpcode.C_QuestTrack;
    }
    public sealed partial class RangeAttack
    {
        public override PacketOpcode Opcode => PacketOpcode.C_RangeAttack;
    }
    public sealed partial class RankRequest
    {
        public override PacketOpcode Opcode => PacketOpcode.C_RankRequest;
    }
    public sealed partial class RankSearch
    {
        public override PacketOpcode Opcode => PacketOpcode.C_RankSearch;
    }
    public sealed partial class RequestActivationKey
    {
        public override PacketOpcode Opcode => PacketOpcode.C_RequestActivationKey;
    }
    public sealed partial class RequestPasswordReset
    {
        public override PacketOpcode Opcode => PacketOpcode.C_RequestPasswordReset;
    }
    public sealed partial class ResetPassword
    {
        public override PacketOpcode Opcode => PacketOpcode.C_ResetPassword;
    }
    public sealed partial class SelectLanguage
    {
        public override PacketOpcode Opcode => PacketOpcode.C_SelectLanguage;
    }
    public sealed partial class SendCompanionFilters
    {
        public override PacketOpcode Opcode => PacketOpcode.C_SendCompanionFilters;
    }
    public sealed partial class StartGame
    {
        public override PacketOpcode Opcode => PacketOpcode.C_StartGame;
    }
    public sealed partial class Taming
    {
        public override PacketOpcode Opcode => PacketOpcode.C_Taming;
    }
    public sealed partial class TamingSuccess
    {
        public override PacketOpcode Opcode => PacketOpcode.C_TamingSuccess;
    }
    public sealed partial class TeleportRing
    {
        public override PacketOpcode Opcode => PacketOpcode.C_TeleportRing;
    }
    public sealed partial class TownRevive
    {
        public override PacketOpcode Opcode => PacketOpcode.C_TownRevive;
    }
    public sealed partial class TradeAddGold
    {
        public override PacketOpcode Opcode => PacketOpcode.C_TradeAddGold;
    }
    public sealed partial class TradeAddItem
    {
        public override PacketOpcode Opcode => PacketOpcode.C_TradeAddItem;
    }
    public sealed partial class TradeClose
    {
        public override PacketOpcode Opcode => PacketOpcode.C_TradeClose;
    }
    public sealed partial class TradeConfirm
    {
        public override PacketOpcode Opcode => PacketOpcode.C_TradeConfirm;
    }
    public sealed partial class TradeRequest
    {
        public override PacketOpcode Opcode => PacketOpcode.C_TradeRequest;
    }
    public sealed partial class TradeRequestResponse
    {
        public override PacketOpcode Opcode => PacketOpcode.C_TradeRequestResponse;
    }
    public sealed partial class Turn
    {
        public override PacketOpcode Opcode => PacketOpcode.C_Turn;
    }
}

namespace Library.Network.ServerPackets
{
    public sealed partial class Activation
    {
        public override PacketOpcode Opcode => PacketOpcode.S_Activation;
    }
    public sealed partial class AutoPathChanged
    {
        public override PacketOpcode Opcode => PacketOpcode.S_AutoPathChanged;
    }
    public sealed partial class BlockAdd
    {
        public override PacketOpcode Opcode => PacketOpcode.S_BlockAdd;
    }
    public sealed partial class BlockRemove
    {
        public override PacketOpcode Opcode => PacketOpcode.S_BlockRemove;
    }
    public sealed partial class BuffAdd
    {
        public override PacketOpcode Opcode => PacketOpcode.S_BuffAdd;
    }
    public sealed partial class BuffChanged
    {
        public override PacketOpcode Opcode => PacketOpcode.S_BuffChanged;
    }
    public sealed partial class BuffPaused
    {
        public override PacketOpcode Opcode => PacketOpcode.S_BuffPaused;
    }
    public sealed partial class BuffRemove
    {
        public override PacketOpcode Opcode => PacketOpcode.S_BuffRemove;
    }
    public sealed partial class BuffTime
    {
        public override PacketOpcode Opcode => PacketOpcode.S_BuffTime;
    }
    public sealed partial class BundleClose
    {
        public override PacketOpcode Opcode => PacketOpcode.S_BundleClose;
    }
    public sealed partial class BundleOpen
    {
        public override PacketOpcode Opcode => PacketOpcode.S_BundleOpen;
    }
    public sealed partial class ChangeAttackMode
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ChangeAttackMode;
    }
    public sealed partial class ChangePassword
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ChangePassword;
    }
    public sealed partial class ChangePetMode
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ChangePetMode;
    }
    public sealed partial class Chat
    {
        public override PacketOpcode Opcode => PacketOpcode.S_Chat;
    }
    public sealed partial class CombatTime
    {
        public override PacketOpcode Opcode => PacketOpcode.S_CombatTime;
    }
    public sealed partial class CompanionAdopt
    {
        public override PacketOpcode Opcode => PacketOpcode.S_CompanionAdopt;
    }
    public sealed partial class CompanionItemsGained
    {
        public override PacketOpcode Opcode => PacketOpcode.S_CompanionItemsGained;
    }
    public sealed partial class CompanionRelease
    {
        public override PacketOpcode Opcode => PacketOpcode.S_CompanionRelease;
    }
    public sealed partial class CompanionRetrieve
    {
        public override PacketOpcode Opcode => PacketOpcode.S_CompanionRetrieve;
    }
    public sealed partial class CompanionShapeUpdate
    {
        public override PacketOpcode Opcode => PacketOpcode.S_CompanionShapeUpdate;
    }
    public sealed partial class CompanionSkillUpdate
    {
        public override PacketOpcode Opcode => PacketOpcode.S_CompanionSkillUpdate;
    }
    public sealed partial class CompanionStore
    {
        public override PacketOpcode Opcode => PacketOpcode.S_CompanionStore;
    }
    public sealed partial class CompanionUnlock
    {
        public override PacketOpcode Opcode => PacketOpcode.S_CompanionUnlock;
    }
    public sealed partial class CompanionUpdate
    {
        public override PacketOpcode Opcode => PacketOpcode.S_CompanionUpdate;
    }
    public sealed partial class CompanionWeightUpdate
    {
        public override PacketOpcode Opcode => PacketOpcode.S_CompanionWeightUpdate;
    }
    public sealed partial class CraftingEnded
    {
        public override PacketOpcode Opcode => PacketOpcode.S_CraftingEnded;
    }
    public sealed partial class CraftingStarted
    {
        public override PacketOpcode Opcode => PacketOpcode.S_CraftingStarted;
    }
    public sealed partial class CraftingState
    {
        public override PacketOpcode Opcode => PacketOpcode.S_CraftingState;
    }
    public sealed partial class CurrencyChanged
    {
        public override PacketOpcode Opcode => PacketOpcode.S_CurrencyChanged;
    }
    public sealed partial class DataObjectHealthMana
    {
        public override PacketOpcode Opcode => PacketOpcode.S_DataObjectHealthMana;
    }
    public sealed partial class DataObjectItem
    {
        public override PacketOpcode Opcode => PacketOpcode.S_DataObjectItem;
    }
    public sealed partial class DataObjectLocation
    {
        public override PacketOpcode Opcode => PacketOpcode.S_DataObjectLocation;
    }
    public sealed partial class DataObjectMaxHealthMana
    {
        public override PacketOpcode Opcode => PacketOpcode.S_DataObjectMaxHealthMana;
    }
    public sealed partial class DataObjectMonster
    {
        public override PacketOpcode Opcode => PacketOpcode.S_DataObjectMonster;
    }
    public sealed partial class DataObjectPlayer
    {
        public override PacketOpcode Opcode => PacketOpcode.S_DataObjectPlayer;
    }
    public sealed partial class DataObjectRemove
    {
        public override PacketOpcode Opcode => PacketOpcode.S_DataObjectRemove;
    }
    public sealed partial class DayChanged
    {
        public override PacketOpcode Opcode => PacketOpcode.S_DayChanged;
    }
    public sealed partial class DeleteCharacter
    {
        public override PacketOpcode Opcode => PacketOpcode.S_DeleteCharacter;
    }
    public sealed partial class DisciplineExperienceChanged
    {
        public override PacketOpcode Opcode => PacketOpcode.S_DisciplineExperienceChanged;
    }
    public sealed partial class DisciplineUpdate
    {
        public override PacketOpcode Opcode => PacketOpcode.S_DisciplineUpdate;
    }
    public sealed partial class FishingStats
    {
        public override PacketOpcode Opcode => PacketOpcode.S_FishingStats;
    }
    public sealed partial class FocusChanged
    {
        public override PacketOpcode Opcode => PacketOpcode.S_FocusChanged;
    }
    public sealed partial class FortuneUpdate
    {
        public override PacketOpcode Opcode => PacketOpcode.S_FortuneUpdate;
    }
    public sealed partial class FriendAdd
    {
        public override PacketOpcode Opcode => PacketOpcode.S_FriendAdd;
    }
    public sealed partial class FriendRemove
    {
        public override PacketOpcode Opcode => PacketOpcode.S_FriendRemove;
    }
    public sealed partial class FriendUpdate
    {
        public override PacketOpcode Opcode => PacketOpcode.S_FriendUpdate;
    }
    public sealed partial class GainedExperience
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GainedExperience;
    }
    public sealed partial class GameLogout
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GameLogout;
    }
    public sealed partial class GameStoreData
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GameStoreData;
    }
    public sealed partial class GameStoreFavouriteChanged
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GameStoreFavouriteChanged;
    }
    public sealed partial class GameStoreGift
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GameStoreGift;
    }
    public sealed partial class GameStoreTopItems
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GameStoreTopItems;
    }
    public sealed partial class GroupInvite
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GroupInvite;
    }
    public sealed partial class GroupLFG
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GroupLFG;
    }
    public sealed partial class GroupLootResult
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GroupLootResult;
    }
    public sealed partial class GroupLootUpdate
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GroupLootUpdate;
    }
    public sealed partial class GroupLootVotePrompt
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GroupLootVotePrompt;
    }
    public sealed partial class GroupMember
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GroupMember;
    }
    public sealed partial class GroupRemove
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GroupRemove;
    }
    public sealed partial class GroupRequest
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GroupRequest;
    }
    public sealed partial class GroupSwitch
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GroupSwitch;
    }
    public sealed partial class GroupUpdate
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GroupUpdate;
    }
    public sealed partial class GuildCastleInfo
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GuildCastleInfo;
    }
    public sealed partial class GuildChanged
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GuildChanged;
    }
    public sealed partial class GuildConquestDate
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GuildConquestDate;
    }
    public sealed partial class GuildConquestFinished
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GuildConquestFinished;
    }
    public sealed partial class GuildConquestStarted
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GuildConquestStarted;
    }
    public sealed partial class GuildCreate
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GuildCreate;
    }
    public sealed partial class GuildDayReset
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GuildDayReset;
    }
    public sealed partial class GuildFundsChanged
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GuildFundsChanged;
    }
    public sealed partial class GuildGetItem
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GuildGetItem;
    }
    public sealed partial class GuildIncreaseMember
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GuildIncreaseMember;
    }
    public sealed partial class GuildIncreaseStorage
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GuildIncreaseStorage;
    }
    public sealed partial class GuildInfo
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GuildInfo;
    }
    public sealed partial class GuildInvite
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GuildInvite;
    }
    public sealed partial class GuildInviteMember
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GuildInviteMember;
    }
    public sealed partial class GuildKick
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GuildKick;
    }
    public sealed partial class GuildMemberContribution
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GuildMemberContribution;
    }
    public sealed partial class GuildMemberOffline
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GuildMemberOffline;
    }
    public sealed partial class GuildMemberOnline
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GuildMemberOnline;
    }
    public sealed partial class GuildNewItem
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GuildNewItem;
    }
    public sealed partial class GuildNoticeChanged
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GuildNoticeChanged;
    }
    public sealed partial class GuildStats
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GuildStats;
    }
    public sealed partial class GuildTax
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GuildTax;
    }
    public sealed partial class GuildUpdate
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GuildUpdate;
    }
    public sealed partial class GuildWar
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GuildWar;
    }
    public sealed partial class GuildWarFinished
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GuildWarFinished;
    }
    public sealed partial class GuildWarStarted
    {
        public override PacketOpcode Opcode => PacketOpcode.S_GuildWarStarted;
    }
    public sealed partial class HealthChanged
    {
        public override PacketOpcode Opcode => PacketOpcode.S_HealthChanged;
    }
    public sealed partial class HelmetToggle
    {
        public override PacketOpcode Opcode => PacketOpcode.S_HelmetToggle;
    }
    public sealed partial class InformMaxExperience
    {
        public override PacketOpcode Opcode => PacketOpcode.S_InformMaxExperience;
    }
    public sealed partial class Inspect
    {
        public override PacketOpcode Opcode => PacketOpcode.S_Inspect;
    }
    public sealed partial class ItemAcessoryRefined
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ItemAcessoryRefined;
    }
    public sealed partial class ItemChanged
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ItemChanged;
    }
    public sealed partial class ItemDelete
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ItemDelete;
    }
    public sealed partial class ItemDurability
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ItemDurability;
    }
    public sealed partial class ItemExperience
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ItemExperience;
    }
    public sealed partial class ItemLock
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ItemLock;
    }
    public sealed partial class ItemMove
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ItemMove;
    }
    public sealed partial class ItemSort
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ItemSort;
    }
    public sealed partial class ItemSplit
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ItemSplit;
    }
    public sealed partial class ItemStatsChanged
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ItemStatsChanged;
    }
    public sealed partial class ItemStatsRefreshed
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ItemStatsRefreshed;
    }
    public sealed partial class ItemUseDelay
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ItemUseDelay;
    }
    public sealed partial class ItemsChanged
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ItemsChanged;
    }
    public sealed partial class ItemsGained
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ItemsGained;
    }
    public sealed partial class JoinInstance
    {
        public override PacketOpcode Opcode => PacketOpcode.S_JoinInstance;
    }
    public sealed partial class LevelChanged
    {
        public override PacketOpcode Opcode => PacketOpcode.S_LevelChanged;
    }
    public sealed partial class Login
    {
        public override PacketOpcode Opcode => PacketOpcode.S_Login;
    }
    public sealed partial class LootBoxClose
    {
        public override PacketOpcode Opcode => PacketOpcode.S_LootBoxClose;
    }
    public sealed partial class LootBoxOpen
    {
        public override PacketOpcode Opcode => PacketOpcode.S_LootBoxOpen;
    }
    public sealed partial class MagicCooldown
    {
        public override PacketOpcode Opcode => PacketOpcode.S_MagicCooldown;
    }
    public sealed partial class MagicLeveled
    {
        public override PacketOpcode Opcode => PacketOpcode.S_MagicLeveled;
    }
    public sealed partial class MagicToggle
    {
        public override PacketOpcode Opcode => PacketOpcode.S_MagicToggle;
    }
    public sealed partial class MailDelete
    {
        public override PacketOpcode Opcode => PacketOpcode.S_MailDelete;
    }
    public sealed partial class MailItemDelete
    {
        public override PacketOpcode Opcode => PacketOpcode.S_MailItemDelete;
    }
    public sealed partial class MailList
    {
        public override PacketOpcode Opcode => PacketOpcode.S_MailList;
    }
    public sealed partial class MailNew
    {
        public override PacketOpcode Opcode => PacketOpcode.S_MailNew;
    }
    public sealed partial class MailSend
    {
        public override PacketOpcode Opcode => PacketOpcode.S_MailSend;
    }
    public sealed partial class ManaChanged
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ManaChanged;
    }
    public sealed partial class MapChanged
    {
        public override PacketOpcode Opcode => PacketOpcode.S_MapChanged;
    }
    public sealed partial class MapEffect
    {
        public override PacketOpcode Opcode => PacketOpcode.S_MapEffect;
    }
    public sealed partial class MarketPlaceBuy
    {
        public override PacketOpcode Opcode => PacketOpcode.S_MarketPlaceBuy;
    }
    public sealed partial class MarketPlaceConsign
    {
        public override PacketOpcode Opcode => PacketOpcode.S_MarketPlaceConsign;
    }
    public sealed partial class MarketPlaceConsignChanged
    {
        public override PacketOpcode Opcode => PacketOpcode.S_MarketPlaceConsignChanged;
    }
    public sealed partial class MarketPlaceHistory
    {
        public override PacketOpcode Opcode => PacketOpcode.S_MarketPlaceHistory;
    }
    public sealed partial class MarketPlaceSearch
    {
        public override PacketOpcode Opcode => PacketOpcode.S_MarketPlaceSearch;
    }
    public sealed partial class MarketPlaceSearchCount
    {
        public override PacketOpcode Opcode => PacketOpcode.S_MarketPlaceSearchCount;
    }
    public sealed partial class MarketPlaceSearchIndex
    {
        public override PacketOpcode Opcode => PacketOpcode.S_MarketPlaceSearchIndex;
    }
    public sealed partial class MarketPlaceStoreBuy
    {
        public override PacketOpcode Opcode => PacketOpcode.S_MarketPlaceStoreBuy;
    }
    public sealed partial class MarriageInfo
    {
        public override PacketOpcode Opcode => PacketOpcode.S_MarriageInfo;
    }
    public sealed partial class MarriageInvite
    {
        public override PacketOpcode Opcode => PacketOpcode.S_MarriageInvite;
    }
    public sealed partial class MarriageMakeRing
    {
        public override PacketOpcode Opcode => PacketOpcode.S_MarriageMakeRing;
    }
    public sealed partial class MarriageOnlineChanged
    {
        public override PacketOpcode Opcode => PacketOpcode.S_MarriageOnlineChanged;
    }
    public sealed partial class MarriageRemoveRing
    {
        public override PacketOpcode Opcode => PacketOpcode.S_MarriageRemoveRing;
    }
    public sealed partial class MilestoneEarned
    {
        public override PacketOpcode Opcode => PacketOpcode.S_MilestoneEarned;
    }
    public sealed partial class MountFailed
    {
        public override PacketOpcode Opcode => PacketOpcode.S_MountFailed;
    }
    public sealed partial class NPCAccessoryLevelUp
    {
        public override PacketOpcode Opcode => PacketOpcode.S_NPCAccessoryLevelUp;
    }
    public sealed partial class NPCAccessoryRefine
    {
        public override PacketOpcode Opcode => PacketOpcode.S_NPCAccessoryRefine;
    }
    public sealed partial class NPCAccessoryUpgrade
    {
        public override PacketOpcode Opcode => PacketOpcode.S_NPCAccessoryUpgrade;
    }
    public sealed partial class NPCClose
    {
        public override PacketOpcode Opcode => PacketOpcode.S_NPCClose;
    }
    public sealed partial class NPCMasterRefine
    {
        public override PacketOpcode Opcode => PacketOpcode.S_NPCMasterRefine;
    }
    public sealed partial class NPCRefine
    {
        public override PacketOpcode Opcode => PacketOpcode.S_NPCRefine;
    }
    public sealed partial class NPCRefineRetrieve
    {
        public override PacketOpcode Opcode => PacketOpcode.S_NPCRefineRetrieve;
    }
    public sealed partial class NPCRefinementStone
    {
        public override PacketOpcode Opcode => PacketOpcode.S_NPCRefinementStone;
    }
    public sealed partial class NPCRepair
    {
        public override PacketOpcode Opcode => PacketOpcode.S_NPCRepair;
    }
    public sealed partial class NPCResponse
    {
        public override PacketOpcode Opcode => PacketOpcode.S_NPCResponse;
    }
    public sealed partial class NPCRoll
    {
        public override PacketOpcode Opcode => PacketOpcode.S_NPCRoll;
    }
    public sealed partial class NPCSocketCombine
    {
        public override PacketOpcode Opcode => PacketOpcode.S_NPCSocketCombine;
    }
    public sealed partial class NPCSocketItem
    {
        public override PacketOpcode Opcode => PacketOpcode.S_NPCSocketItem;
    }
    public sealed partial class NPCWeaponCraft
    {
        public override PacketOpcode Opcode => PacketOpcode.S_NPCWeaponCraft;
    }
    public sealed partial class NewAccount
    {
        public override PacketOpcode Opcode => PacketOpcode.S_NewAccount;
    }
    public sealed partial class NewCharacter
    {
        public override PacketOpcode Opcode => PacketOpcode.S_NewCharacter;
    }
    public sealed partial class NewMagic
    {
        public override PacketOpcode Opcode => PacketOpcode.S_NewMagic;
    }
    public sealed partial class ObjectAttack
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObjectAttack;
    }
    public sealed partial class ObjectBuffAdd
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObjectBuffAdd;
    }
    public sealed partial class ObjectBuffRemove
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObjectBuffRemove;
    }
    public sealed partial class ObjectDash
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObjectDash;
    }
    public sealed partial class ObjectDied
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObjectDied;
    }
    public sealed partial class ObjectEffect
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObjectEffect;
    }
    public sealed partial class ObjectFishing
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObjectFishing;
    }
    public sealed partial class ObjectHarvest
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObjectHarvest;
    }
    public sealed partial class ObjectHarvested
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObjectHarvested;
    }
    public sealed partial class ObjectHide
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObjectHide;
    }
    public sealed partial class ObjectIdle
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObjectIdle;
    }
    public sealed partial class ObjectItem
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObjectItem;
    }
    public sealed partial class ObjectLeveled
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObjectLeveled;
    }
    public sealed partial class ObjectMagic
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObjectMagic;
    }
    public sealed partial class ObjectMining
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObjectMining;
    }
    public sealed partial class ObjectMonster
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObjectMonster;
    }
    public sealed partial class ObjectMount
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObjectMount;
    }
    public sealed partial class ObjectMove
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObjectMove;
    }
    public sealed partial class ObjectNPC
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObjectNPC;
    }
    public sealed partial class ObjectNameColour
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObjectNameColour;
    }
    public sealed partial class ObjectPetOwnerChanged
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObjectPetOwnerChanged;
    }
    public sealed partial class ObjectPlayer
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObjectPlayer;
    }
    public sealed partial class ObjectPoison
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObjectPoison;
    }
    public sealed partial class ObjectProjectile
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObjectProjectile;
    }
    public sealed partial class ObjectPushed
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObjectPushed;
    }
    public sealed partial class ObjectRangeAttack
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObjectRangeAttack;
    }
    public sealed partial class ObjectRemove
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObjectRemove;
    }
    public sealed partial class ObjectRevive
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObjectRevive;
    }
    public sealed partial class ObjectShow
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObjectShow;
    }
    public sealed partial class ObjectSpell
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObjectSpell;
    }
    public sealed partial class ObjectSpellChanged
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObjectSpellChanged;
    }
    public sealed partial class ObjectStats
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObjectStats;
    }
    public sealed partial class ObjectStruck
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObjectStruck;
    }
    public sealed partial class ObjectTaming
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObjectTaming;
    }
    public sealed partial class ObjectTurn
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObjectTurn;
    }
    public sealed partial class ObservableSwitch
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ObservableSwitch;
    }
    public sealed partial class PlayerChangeUpdate
    {
        public override PacketOpcode Opcode => PacketOpcode.S_PlayerChangeUpdate;
    }
    public sealed partial class PlayerUpdate
    {
        public override PacketOpcode Opcode => PacketOpcode.S_PlayerUpdate;
    }
    public sealed partial class QuestCancelled
    {
        public override PacketOpcode Opcode => PacketOpcode.S_QuestCancelled;
    }
    public sealed partial class QuestChanged
    {
        public override PacketOpcode Opcode => PacketOpcode.S_QuestChanged;
    }
    public sealed partial class RankSearch
    {
        public override PacketOpcode Opcode => PacketOpcode.S_RankSearch;
    }
    public sealed partial class Rankings
    {
        public override PacketOpcode Opcode => PacketOpcode.S_Rankings;
    }
    public sealed partial class RefineList
    {
        public override PacketOpcode Opcode => PacketOpcode.S_RefineList;
    }
    public sealed partial class RequestActivationKey
    {
        public override PacketOpcode Opcode => PacketOpcode.S_RequestActivationKey;
    }
    public sealed partial class RequestPasswordReset
    {
        public override PacketOpcode Opcode => PacketOpcode.S_RequestPasswordReset;
    }
    public sealed partial class ResetPassword
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ResetPassword;
    }
    public sealed partial class ReviveTimers
    {
        public override PacketOpcode Opcode => PacketOpcode.S_ReviveTimers;
    }
    public sealed partial class SafeZoneChanged
    {
        public override PacketOpcode Opcode => PacketOpcode.S_SafeZoneChanged;
    }
    public sealed partial class SelectLogout
    {
        public override PacketOpcode Opcode => PacketOpcode.S_SelectLogout;
    }
    public sealed partial class SendCompanionFilters
    {
        public override PacketOpcode Opcode => PacketOpcode.S_SendCompanionFilters;
    }
    public sealed partial class SetTimer
    {
        public override PacketOpcode Opcode => PacketOpcode.S_SetTimer;
    }
    public sealed partial class StartGame
    {
        public override PacketOpcode Opcode => PacketOpcode.S_StartGame;
    }
    public sealed partial class StartObserver
    {
        public override PacketOpcode Opcode => PacketOpcode.S_StartObserver;
    }
    public sealed partial class StatsUpdate
    {
        public override PacketOpcode Opcode => PacketOpcode.S_StatsUpdate;
    }
    public sealed partial class StorageSize
    {
        public override PacketOpcode Opcode => PacketOpcode.S_StorageSize;
    }
    public sealed partial class TimeOfDayChanged
    {
        public override PacketOpcode Opcode => PacketOpcode.S_TimeOfDayChanged;
    }
    public sealed partial class TradeAddGold
    {
        public override PacketOpcode Opcode => PacketOpcode.S_TradeAddGold;
    }
    public sealed partial class TradeAddItem
    {
        public override PacketOpcode Opcode => PacketOpcode.S_TradeAddItem;
    }
    public sealed partial class TradeClose
    {
        public override PacketOpcode Opcode => PacketOpcode.S_TradeClose;
    }
    public sealed partial class TradeGoldAdded
    {
        public override PacketOpcode Opcode => PacketOpcode.S_TradeGoldAdded;
    }
    public sealed partial class TradeItemAdded
    {
        public override PacketOpcode Opcode => PacketOpcode.S_TradeItemAdded;
    }
    public sealed partial class TradeOpen
    {
        public override PacketOpcode Opcode => PacketOpcode.S_TradeOpen;
    }
    public sealed partial class TradeRequest
    {
        public override PacketOpcode Opcode => PacketOpcode.S_TradeRequest;
    }
    public sealed partial class TradeUnlock
    {
        public override PacketOpcode Opcode => PacketOpcode.S_TradeUnlock;
    }
    public sealed partial class UserLocation
    {
        public override PacketOpcode Opcode => PacketOpcode.S_UserLocation;
    }
    public sealed partial class UserMilestones
    {
        public override PacketOpcode Opcode => PacketOpcode.S_UserMilestones;
    }
    public sealed partial class WeightUpdate
    {
        public override PacketOpcode Opcode => PacketOpcode.S_WeightUpdate;
    }
}
