using Library;

namespace Server.Envir.Translations
{
    [ConfigPath(@".\Translations\ChineseMessages.ini")]
    public class ChineseMessages : StringMessages
    {
        public override string BannedWrongPassword { get; set; } = "错误密码登录尝试次数太多";


        public override string PaymentComplete { get; set; } = "你成功购买{0}游戏币";
        public override string PaymentFailed { get; set; } = "你因为支付失败被扣除{0}游戏币";
        public override string ReferralPaymentComplete { get; set; } = "你推荐的一个用户购买了游戏币，你因此获得{0}赏金奖励";
        public override string ReferralPaymentFailed { get; set; } = "你推荐的用户购买游戏币失败，你被扣除之前得到的{0}赏金奖励";
        public override string GameGoldLost { get; set; } = "你被移除{0}游戏币";
        public override string GameGoldRefund { get; set; } = "你获得{0}游戏币返还";
        public override string HuntGoldRefund { get; set; } = "你获得{0}赏金返还";


        public override string Welcome { get; set; } = "欢迎来到传奇3，请开启你的游戏之旅吧！";
        public override string WelcomeObserver { get; set; } = "你正在使用观察者模式观看{0}的视角，想要退出观察者模式请退出登录";
        public override string ObserverChangeFail { get; set; } = "你只能在安全区设置自己是否允许他人观看你的视角";
        public override string OnlineCount { get; set; } = "当前在线人数:{0}，观察者在线人数:{1}";
        public override string ObserverCount { get; set; } = "现在有{0}个观察者正在观看你的视角";
        public override string CannotFindPlayer { get; set; } = "无法找到角色:{0}";
        public override string AlreadyBlocked { get; set; } = "{0}已经在你的黑名单上";
        public override string BlockingWhisper { get; set; } = "你当前拒绝他人跟你私聊";
        public override string PlayerBlockingWhisper { get; set; } = "玩家:{0}当前拒绝私聊";
        public override string GlobalDelay { get; set; } = "你需要在{0}秒之后才能下一次全服喊话";
        public override string GlobalLevel { get; set; } = "你需要达到33级才能全服喊话";
        public override string ShoutDelay { get; set; } = "你需要在{0}秒之后才能下一次喊话";
        public override string ShoutLevel { get; set; } = "你需要达到2级才能喊话";
        public override string DiceRoll { get; set; } = "[ROLL] - {0}掷骰子在{2}点里掷出{1}点";
        public override string TradingEnabled { get; set; } = "允许交易";
        public override string TradingDisabled { get; set; } = "拒绝交易";
        public override string WhisperEnabled { get; set; } = "允许私聊";
        public override string WhisperDisabled { get; set; } = "拒绝私聊";
        public override string GuildInviteEnabled { get; set; } = "允许加入行会";
        public override string GuildInviteDisabled { get; set; } = "拒绝加入行会";
        public override string ObserverNotLoggedIn { get; set; } = "你需要登录账户才能在观察者模式下聊天";
        public override string Poisoned { get; set; } = "你中毒了";
        public override string MurderedBy { get; set; } = "你被{0}杀死了";
        public override string Curse { get; set; } = "你杀死了{0}，厄运将伴随你...";
        public override string Murdered { get; set; } = "你杀死了{0}";
        public override string Protected { get; set; } = "你受到正当防卫规则的保护";
        public override string Killed { get; set; } = "你被{0}正当防卫击杀";
        public override string Died { get; set; } = "你在战斗中阵亡了";
        public override string GroupRecallEnabled { get; set; } = "允许天地合一";
        public override string GroupRecallDisabled { get; set; } = "拒绝天地合一";
        public override string AlreadyFriended { get; set; } = "{0}已经在你的好友列表.";
        public override string FriendStateChanged { get; set; } = "{0}现在{1}";

        public override string NeedMaxLevel { get; set; } = "你需要低于{0}等级才能继续";
        public override string NeedLevel { get; set; } = "你需要达到{0}等级才能进入";
        public override string NeedItem { get; set; } = "你需要一个'{0}'才能进入";
        public override string NeedMonster { get; set; } = "入口被封印了...";
        public override string NeedClass { get; set; } = "你的职业必须为{0}才能继续";


        public override string ConquestStarted { get; set; } = "{0}攻城战开始了";
        public override string ConquestFinished { get; set; } = "{0}攻城战结束了";
        public override string ConquestCapture { get; set; } = "{0}占领了{1}";
        public override string ConquestOwner { get; set; } = "{0}是{1}的占领者";
        public override string ConquestLost { get; set; } = "{0}失去了{1}";
        public override string ConquestTakingFlag { get; set; } = "{0} 正在为 {1} 夺取战旗，需守住 {2} 秒。";
        public override string ConquestPreventingFlag { get; set; } = "{0} 正在阻止 {1} 为 {2} 夺取战旗。";
        public override string ConquestNotTakingFlag { get; set; } = "{0} 已停止为 {1} 夺取战旗。";


        public override string BossSpawn { get; set; } = "领主刷新在{0}";
        public override string HarvestRare { get; set; } = "有价值的珍稀物品需要在{0}的尸体里挖取";
        public override string NetherGateOpen { get; set; } = "异界之门开启，地图：{0}，坐标：{1}";
        public override string NetherGateClosed { get; set; } = "异界之门关闭";
        public override string HarvestNothing { get; set; } = "没有获得任何物品";
        public override string HarvestCarry { get; set; } = "你背包已满，无法再装载任何物品";
        public override string HarvestOwner { get; set; } = "你无法挖取当前怪物尸体";
        public override string LairGateOpen { get; set; } = "赤龙石门开启，地图：{0}，坐标：{1}";
        public override string LairGateClosed { get; set; } = "赤龙石门关闭";


        public override string Expired { get; set; } = "你的{0}失效了";
        public override string CannotTownTeleport { get; set; } = "无法传送到该地图";
        public override string CannotRandomTeleport { get; set; } = "当前地图无法使用随机传送卷";
        public override string ConnotResetCompanionSkill { get; set; } = "为了避免误操作，要使用{0}请输入'@宠物技能{1}'";
        public override string MagicMaxLevelReached { get; set; } = "您已达到最高{0}级";
        public override string LearnBookFailed { get; set; } = "技能书太过残破,修炼技能失败";
        public override string LearnBookSuccess { get; set; } = "恭喜你，你已经成功的掌握{0}";
        public override string LearnBook4Failed { get; set; } = "需要 {0} 张技能页才能提升 {1} 级技能。";
        public override string LearnBook4Success { get; set; } = "恭喜你，你已经成功的掌握{1}级{0}";
        public override string StorageSafeZone { get; set; } = "你在非安全区无法使用仓库";
        public override string GuildStoragePermission { get; set; } = "你没有从行会仓库取出物品的权限";
        public override string GuildStorageSafeZone { get; set; } = "你在非安全区无法使用行会仓库";
        public override string CompanionNoRoom { get; set; } = "你的宠物已经无法携带更多物品";
        public override string StorageLimit { get; set; } = "你不能再扩展存储空间了";
        public override string NotEnoughBagSpaceAvailable { get; set; } = "行李空间不足";
        public override string CannotUseItemWithSafeZone { get; set; } = "你不能在包含安全区的地图使用 [{0}]。";
        public override string NoEmptyInventorySlot { get; set; } = "你的背包没有空闲格位";


        public override string MarryAlreadyMarried { get; set; } = "你已经结婚了";
        public override string MarryNeedLevel { get; set; } = "你需要达到22级才能结婚";
        public override string MarryNeedGold { get; set; } = "你没有足够的500,000 金币支付结婚费用";
        public override string MarryNotFacing { get; set; } = "你需要面对你的伴侣才能求婚";
        public override string MarryTargetAlreadyMarried { get; set; } = "{0}已经结婚了";
        public override string MarryTargetHasProposal { get; set; } = "已经有人向{0}求婚了";
        public override string MarryTargetNeedLevel { get; set; } = "{0}需要达到22级才能结婚";
        public override string MarryTargetNeedGold { get; set; } = "{0}没有足够的金币无法和你结婚";
        public override string MarryDead { get; set; } = "你不能和死人结婚";
        public override string MarryComplete { get; set; } = "恭喜你，你现在和{0}结婚了";
        public override string MarryDivorce { get; set; } = "你和{0}离婚了";
        public override string MarryDivorced { get; set; } = "{0}和你离婚了";
        public override string NotMarried { get; set; } = "你尚未结婚";
        public override string MarryNotRing { get; set; } = "该戒指不是结婚戒指";
        public override string MarryTeleportDead { get; set; } = "你处于死亡状态，无法传送到你的配偶身边";
        public override string MarryTeleportPK { get; set; } = "你处于红名状态，无法传送到你的配偶身边";
        public override string MarryTeleportDelay { get; set; } = "你需要等待{0}才能传送到你的配偶身边";
        public override string MarryTeleportOffline { get; set; } = "你的配偶处于离线状态，无法传送到你的配偶身边";
        public override string MarryTeleportPartnerDead { get; set; } = "你的配偶处于死亡状态，无法传送到你的配偶身边";
        public override string MarryTeleportMap { get; set; } = "你配偶所在的区域拒绝夫妻传送，无法传送到你的配偶身边";
        public override string MarryTeleportMapEscape { get; set; } = "你所在的区域拒绝夫妻传送";


        public override string CompanionAppearanceAlready { get; set; } = "新的宠物{0}已经可以领养";
        public override string CompanionNeedTicket { get; set; } = "你需要在商城购买一张宠物解锁券来解锁这只新宠物";
        public override string CompanionNeedItem { get; set; } = "你需要拥有 {0} 才能解锁新的宠物外观。";
        public override string CompanionSkillEnabled { get; set; } = "宠物可以使用{0}级的技能";
        public override string CompanionSkillDisabled { get; set; } = "宠物不能使用{0}级的技能";
        public override string CompanionAppearanceLocked { get; set; } = "新宠物{0}目前尚未解锁，你无法购买";
        public override string CompanionNeedCurrency { get; set; } = "当前金币不足无法购买宠物";
        public override string CompanionBadName { get; set; } = "该名称不符合宠物命名的规则";
        public override string CompanionFiltersUpdated { get; set; } = "宠物拾取过滤设置已更新";
        public override string CompanionRetrieveFailed { get; set; } = "无法获得{0}宠物，该宠物当前跟随{1}";
        public override string CompanionReleaseFailed { get; set; } = "无法放生{0}宠物，该宠物当前正跟随{1}。";
        public override string QuestSelectReward { get; set; } = "你必须选择任务奖励";
        public override string QuestNeedSpace { get; set; } = "无法完成任务，你的背包空间不足";


        public override string MailSafeZone { get; set; } = "无法从邮件中获得物品，你不在安全区";
        public override string MailNeedSpace { get; set; } = "无法从邮件中获得物品，背包空间不足";
        public override string MailHasItems { get; set; } = "无法删除包含附件物品的邮件";
        public override string MailNotFound { get; set; } = "{0}不存在";
        public override string MailSelfMail { get; set; } = "你不能给自己发邮件";
        public override string MailStorageFull { get; set; } = "收件箱已满无法接收更多的信件了.";
        public override string MailMailCost { get; set; } = "金币不足无法发送邮件";
        public override string MailSendSafeZone { get; set; } = "你不在安全区无法发送带有附件物品的邮件";


        public override string ConsignSafeZone { get; set; } = "你必须在安全区内才可以寄售物品";
        public override string ConsignLimit { get; set; } = "你已达到最大寄售数量";
        public override string ConsignGuildFundsGuild { get; set; } = "你还没有加入行会，无法使用行会基金购买寄售物品";
        public override string ConsignGuildFundsPermission { get; set; } = "你没有足够的权限，无法使用行会基金购买寄售物品";
        public override string ConsignGuildFundsCost { get; set; } = "行会基金不足，无法使用行会基金购买寄售物品";
        public override string ConsignGuildFundsUsed { get; set; } = "{0}使用{1:#,##0}行会基金以每个{4}寄售{2}x{3}";
        public override string ConsignCost { get; set; } = "你买不起这商品";
        public override string ConsignComplete { get; set; } = "商品寄售成功";
        public override string ConsignAlreadySold { get; set; } = "此商品已售出";
        public override string ConsignNotEnough { get; set; } = "没有商品在寄售";
        public override string ConsignBuyOwnItem { get; set; } = "你无法购买自己寄售的商品";
        public override string ConsignBuyGuildFundsGuild { get; set; } = "你还没有加入行会，无法使用行会基金购买物品";
        public override string ConsignBuyGuildFundsPermission { get; set; } = "你没有足够的权限，无法使用行会基金购买物品";
        public override string ConsignBuyGuildFundsCost { get; set; } = "行会基金不足，无法使用行会基金购买物品";
        public override string ConsignBuyGuildFundsUsed { get; set; } = "{0}使用{1:#,##0}行会基金购买了{2}x{3}";
        public override string ConsignBuyCost { get; set; } = "你买不起这商品";


        public override string StoreNotAvailable { get; set; } = "你无法购买此商品，该商品已经下架或者售出";
        public override string StoreNeedSpace { get; set; } = "你不能携带更多商品，你的包裹空间不足";
        public override string StoreCost { get; set; } = "你买不起这商品";


        public override string GuildNeedHorn { get; set; } = "创建公会失败，你没有沃玛号角";
        public override string GuildNeedGold { get; set; } = "创建公会失败，你没有足够的金币";
        public override string GuildBadName { get; set; } = "创建公会失败，行会名称不符合命名规则";
        public override string GuildNameTaken { get; set; } = "创建公会失败，该行会名称已经被使用";
        public override string GuildNoticePermission { get; set; } = "你没有更改公会公告的权限";
        public override string GuildEditMemberPermission { get; set; } = "你没有更改行会成员信息的权限";
        public override string GuildMemberLength { get; set; } = "更改行会头衔失败，行会头衔太长无法编辑";
        public override string GuildMemberNotFound { get; set; } = "找不到行会成员";
        public override string GuildKickPermission { get; set; } = "你没有权限驱逐行会成员";
        public override string GuildKickSelf { get; set; } = "你无法将自己驱逐出行会";
        public override string GuildMemberKicked { get; set; } = "{0}被{1}驱逐出行会";
        public override string GuildKicked { get; set; } = "你被{0}驱逐出行会";
        public override string GuildManagePermission { get; set; } = "你没有管理行会的权限";
        public override string GuildCastleRepairPermission { get; set; } = "你没有权限修复城堡防御设施。";
        public override string GuildGateClosed { get; set; } = "{0} 的 {1} 已关闭";
        public override string GuildGateOpened { get; set; } = "{0} 的 {1} 已开启";
        public override string GuildMemberLimit { get; set; } = "行会已达到最大成员上限";
        public override string GuildMemberCost { get; set; } = "行会没有足够的资金来扩展行会成员上限";
        public override string GuildStorageLimit { get; set; } = "行会仓库已达到最大空间上限";
        public override string GuildStorageCost { get; set; } = "行会没有足够的资金来扩展行会仓库空间";
        public override string GuildInvitePermission { get; set; } = "你没有邀请新成员的权限";
        public override string GuildInviteGuild { get; set; } = "玩家:{0}，已经在另一个行会";
        public override string GuildInviteInvited { get; set; } = "玩家:{0}，正在被邀请加入另一个行会";
        public override string GuildInviteNotAllowed { get; set; } = "玩家:{0}，目前拒绝加入行会";
        public override string GuildInvitedNotAllowed { get; set; } = "{0}希望邀请你加入他的行会{1}，但你目前拒绝加入行会. 请输入命令 @允许加入行会";
        public override string GuildInviteRoom { get; set; } = "你的行会已经达到成员上限了";
        public override string GuildNoGuild { get; set; } = "你当前没有加入任何行会";
        public override string GuildWarPermission { get; set; } = "你没有权限申请开启行会战";
        public override string GuildNotFoundGuild { get; set; } = "无法找到行会{0}";
        public override string GuildWarOwnGuild { get; set; } = "你不能和自己的行会进行行会战";
        public override string GuildAlreadyWar { get; set; } = "你的行会正与{0}进行行会战";
        public override string GuildWarCost { get; set; } = "你的行会金币不足无法申请行会战";
        public override string GuildWarFunds { get; set; } = "{0}使用{1:#,##0}行会基金提交与{2}的行会战";
        public override string GuildConquestCastle { get; set; } = "你已经是城主，无法申请攻城战";
        public override string GuildConquestExists { get; set; } = "你已经申请攻城战";
        public override string GuildConquestBadCastle { get; set; } = "攻城失败";
        public override string GuildConquestProgress { get; set; } = "攻城战期间无法提交申请攻城战";
        public override string GuildConquestNeedItem { get; set; } = "你需要{0}来提交申请{1}攻城战";
        public override string GuildConquestSuccess { get; set; } = "一个行会提交了对你所占领城堡的攻城战";
        public override string GuildConquestDate { get; set; } = "你的行会提交了对{0}的攻城战申请";
        public override string GuildJoinGuild { get; set; } = "你已经加入了行会";
        public override string GuildJoinTime { get; set; } = "你不能加入另一个行会{0}";
        public override string GuildJoinNoGuild { get; set; } = "玩家:{0}，已经离开行会";
        public override string GuildJoinPermission { get; set; } = "玩家:{0}，没有足够的权限邀请你加入行会";
        public override string GuildJoinNoRoom { get; set; } = "{0}的行会已经满员";
        public override string GuildJoinWelcome { get; set; } = "欢迎加入行会:{0}";
        public override string GuildMemberJoined { get; set; } = "{0}邀请{1}加入行会";
        public override string GuildLeaveFailed { get; set; } = "无法离开行会，你目前是行会会长不能离开";
        public override string GuildLeave { get; set; } = "你已经离开了行会";
        public override string GuildMemberLeave { get; set; } = "{0}已经离开行会";
        public override string GuildWarDeath { get; set; } = "{3}行会的{2}在行会战里击败{1}行会的{0}";
        public override string GuildRepairCastleGatesCost { get; set; } = "无法修复城门，你的行会还需要 {0:#,##0} 金币。";
        public override string GuildRepairCastleGuardsCost { get; set; } = "无法修复守卫，你的行会还需要 {0:#,##0} 金币。";

        public override string GroupNoGroup { get; set; } = "你不在一个队伍中";
        public override string GroupNotLeader { get; set; } = "你不是队长";
        public override string GroupMemberNotFound { get; set; } = "无法在队伍中找到{0}";
        public override string GroupAlreadyGrouped { get; set; } = "玩家:{0}，已在其他队伍中";
        public override string GroupAlreadyInvited { get; set; } = "玩家:{0}，正被其他队伍邀请加入组队";
        public override string GroupInviteNotAllowed { get; set; } = "玩家:{0}，拒绝加入组队";
        public override string GroupSelf { get; set; } = "你不可以组自己";
        public override string GroupMemberLimit { get; set; } = "{0}的队伍已经满组";
        public override string GroupRecallDelay { get; set; } = "你无法传送队员{0}";
        public override string GroupRecallMap { get; set; } = "你无法在当前地图使用天地合一";
        public override string GroupRecallNotAllowed { get; set; } = "你拒绝使用天地合一传送";
        public override string GroupRecallMemberNotAllowed { get; set; } = "{0}当前拒绝天地合一";
        public override string GroupRecallFromMap { get; set; } = "你所在的地图无法使用天地合一";
        public override string GroupRecallMemberFromMap { get; set; } = "{0}无法从该地图天地合一传送出去";
        public override string GroupLFGEnabled { get; set; } = "寻找队伍状态已开启，持续 {0} 分钟。";
        public override string GroupLFGExpired { get; set; } = "寻找队伍状态已过期。";
        public override string GroupRequestDeclined { get; set; } = "加入队伍的申请已被拒绝。";


        public override string TradeAlreadyTrading { get; set; } = "你已经在和别人交易了";
        public override string TradeAlreadyHaveRequest { get; set; } = "你已经申请交易";
        public override string TradeNeedFace { get; set; } = "你需要面对玩家来申请交易";
        public override string TradeTargetNotAllowed { get; set; } = "{0}拒绝交易请求";
        public override string TradeTargetAlreadyTrading { get; set; } = "{0}已经在交易中";
        public override string TradeTargetAlreadyHaveRequest { get; set; } = "{0}已经有交易申请";
        public override string TradeNotAllowed { get; set; } = "{0}希望与你交易，但你拒绝交易申请. 如果需要交易请输入命令 @允许交易";
        public override string TradeTargetDead { get; set; } = "你不能跟死亡的玩家交易";
        public override string TradeRequested { get; set; } = "你已将交易申请发送给{0}...";
        public override string TradeWaiting { get; set; } = "等待对方交易确认...";
        public override string TradePartnerWaiting { get; set; } = "对方在等你确认交易...";
        public override string TradeNoGold { get; set; } = "你的金币不足无法交易...";
        public override string TradePartnerNoGold { get; set; } = "对方没有足够的金币交易";
        public override string TradeTooMuchGold { get; set; } = "你无法持有更多的金币";
        public override string TradePartnerTooMuchGold { get; set; } = "对方的金币已经限额无法交易...";
        public override string TradeFailedItemsChanged { get; set; } = "你的物品更换，交易取消";
        public override string TradeFailedPartnerItemsChanged { get; set; } = "{0}的物品更换，交易取消";
        public override string TradeNotEnoughSpace { get; set; } = "你不能携带更多的物品，请整理背包然后在申请交易";
        public override string TradeComplete { get; set; } = "交易完成";


        public override string NPCFundsGuild { get; set; } = "你无法使用行会基金，因为你还没有行会";
        public override string NPCFundsPermission { get; set; } = "你无法使用行会基金，因为你没有权限";
        public override string NPCFundsCost { get; set; } = "无法购买商品，你的行会需要支付{0:#,##0}金币";
        public override string NPCFundsCurrency { get; set; } = "无法购买物品，行会基金仅可用于金币商人。";
        public override string NPCCost { get; set; } = "无法购买商品，你需要支付{0:#,##0}金币";

        public override string NPCNoRoom { get; set; } = "你的背包空间不足";
        public override string NPCFundsBuy { get; set; } = "{0}使用 {1:#,##0}行会基金购买{2}x{3}";
        public override string NPCSellWorthless { get; set; } = "无法出售该商品";
        public override string NPCSellTooMuchGold { get; set; } = "无法出售该商品，你的金币已经达到上限";
        public override string NPCSellResult { get; set; } = "你出售 {0} 件商品，获得 {1:#,##0} {2}。";
        public override string FragmentCost { get; set; } = "无法分解该道具，你需要支付{0:#,##0}金币";
        public override string FragmentSpace { get; set; } = "无法分解该道具，你的背包空间不足";
        public override string FragmentResult { get; set; } = "你将{0}件道具分解，支付{1:#,##0}金币";
        public override string AccessoryLevelCost { get; set; } = "该道具无法提升更高的等级";
        public override string AccessoryLeveled { get; set; } = "恭喜你的{0}已经升级，现在可以提升属性";
        public override string RepairFail { get; set; } = "你无法修理{0}";
        public override string RepairFailRepaired { get; set; } = "你无法修理{0}，它已经修好了";
        public override string RepairFailLocation { get; set; } = "你无法在这里修理{0} ";
        public override string RepairFailCooldown { get; set; } = "你无法特修{0}需要等待{1}的时间";
        public override string NPCRepairGuild { get; set; } = "你无法使用行会基金进行修理，因为你还没有行会";
        public override string NPCRepairPermission { get; set; } = "你无法使用行会基金进行修理，因为你没有权限";
        public override string NPCRepairGuildCost { get; set; } = "无法修理该道具，你的行会需要支付{0:#,##0}金币";
        public override string NPCRepairCost { get; set; } = "无法修理该道具，你需要支付{0:#,##0}金币";
        public override string NPCRepairResult { get; set; } = "你普通修理{0}件道具，支付{1:#,##0}金币";
        public override string NPCRepairSpecialResult { get; set; } = "你特殊修理{0}件道具，支付{1:#,##0}金币";
        public override string NPCRepairGuildResult { get; set; } = "{0}使用{1:#,##0}行会基金修理{2}件道具";
        public override string NPCRefinementGold { get; set; } = "你没有足够的金币";
        public override string NPCRefinementStoneFailedRoom { get; set; } = "精炼石合成失败，无法获得该道具";
        public override string NPCRefinementStoneFailed { get; set; } = "合成精炼石失败";
        public override string NPCRefineNotReady { get; set; } = "无法取出武器，还没炼制完成";
        public override string NPCRefineNoRoom { get; set; } = "无法取出武器，你的背包空间不足";
        public override string NPCRefineSuccess { get; set; } = "恭喜你，你的武器升级成功";
        public override string NPCRefineFailed { get; set; } = "真遗憾，你的武器升级失败";
        public override string NPCMasterRefineGold { get; set; } = "你的金币不足无法完成大师级炼制成功率评估，需要支付:{0:#,##0}";
        public override string NPCMasterRefineChance { get; set; } = "你的成功率是:{0}%";

        public override string AccessoryRefineSuccess { get; set; } = "恭喜你的 {0} 精炼成功，{1} +{2}。";
        public override string AccessoryRefineFailed { get; set; } = "精炼失败，你的 {0} 已经破碎。";
        public override string NPCSocketUnlockSuccess { get; set; } = "镶嵌孔解锁成功。";
        public override string NPCSocketUnlockFailed { get; set; } = "镶嵌孔解锁失败。";
        public override string NPCSocketInsertSuccess { get; set; } = "宝石镶嵌成功。";
        public override string NPCSocketInsertFailed { get; set; } = "宝石镶嵌失败。";
        public override string NPCSocketInsertCursed { get; set; } = "镶嵌孔受到了诅咒。";
        public override string NPCSocketResetSuccess { get; set; } = "所有已镶嵌宝石均已清除。";
        public override string NPCSocketResetFailed { get; set; } = "镶嵌重置失败。";
        public override string NPCSocketCombineNoSpace { get; set; } = "背包中没有空间存放合成后的宝石。";
        public override string NPCSocketCombineFailed { get; set; } = "宝石合成失败，其中一颗宝石已被摧毁。";
        public override string NPCSocketCombineSuccess { get; set; } = "宝石合成成功。";

        public override string ChargeExpire { get; set; } = "{0}的能量已经从你的武器上消失";
        public override string ChargeFail { get; set; } = "无法积蓄{0}的能量";
        public override string CloakCombat { get; set; } = "你无法在战斗中潜行";
        public override string DashFailed { get; set; } = "你的等级不够无法移动对方";
        public override string WraithLevel { get; set; } = "{0}的等级比你高，你无法使用亡灵束缚";
        public override string AbyssLevel { get; set; } = "{0}的等级比你高，你无法使用深渊";
        public override string SkillEffort { get; set; } = "在这个地图使用{0}需要花费更多的能量，你在{1}的时间内无法使用";
        public override string SkillBadMap { get; set; } = "在这个地图无法使用{0}";

        public override string HorseDead { get; set; } = "你处于死亡状态无法骑马";
        public override string HorseOwner { get; set; } = "你没有马可以骑";
        public override string HorseMap { get; set; } = "你所在的地图无法骑马";
        public override string HorseTameInvalidTarget { get; set; } = "该目标无法驯服。";
        public override string HorseTameSuccess { get; set; } = "{0} 已被驯服。";
        public override string AutoPathNoRoute { get; set; } = "无法找到自动寻路路线。";
        public override string AutoPathWaypointLimit { get; set; } = "无法添加更多路径点。";
        public override string InstanceNoAction { get; set; } = "在副本中无法执行此操作。";
        public override string InstanceInvalid { get; set; } = "你无法前往该副本。";
        public override string InstanceInsufficientLevel { get; set; } = "你必须处于 {0} 至 {1} 级之间才能进入副本。";
        public override string InstanceSafeZoneOnly { get; set; } = "你必须在安全区内才能进入副本。";
        public override string InstanceNotInGroup { get; set; } = "你必须在队伍中才能进入副本。";
        public override string InstanceNotInGuild { get; set; } = "你必须加入行会才能进入副本。";
        public override string InstanceNotInCastle { get; set; } = "你的行会必须占领城堡才能进入副本。";
        public override string InstanceTooFewInGroup { get; set; } = "进入副本至少需要 {0} 名玩家。";
        public override string InstanceTooManyInGroup { get; set; } = "进入副本最多允许 {0} 名玩家。";
        public override string InstanceConnectRegionNotSet { get; set; } = "该副本尚未配置连接区域。";
        public override string InstanceUserCooldown { get; set; } = "你在 {0:ddd, dd MMM HH:mm} UTC 之前无法再次进入副本。";
        public override string InstanceGuildCooldown { get; set; } = "你的行会在 {0:ddd, dd MMM HH:mm} UTC 之前无法再次进入副本。";
        public override string InstanceNoSlots { get; set; } = "副本名额已满。";
        public override string InstanceNoRejoin { get; set; } = "无法重新加入该副本。";
        public override string InstanceMissingItem { get; set; } = "你必须携带 {0} 才能进入副本。";
        public override string InstanceNotGroupLeader { get; set; } = "你必须是队长才能开启副本。";
        public override string InstanceNoMap { get; set; } = "前往副本失败。";
        public override string DisciplineMaxLevel { get; set; } = "已达到最高修行等级。";
        public override string DisciplineRequiredLevel { get; set; } = "下一重修行需要等级 {0}。";
        public override string DisciplineRequiredGold { get; set; } = "下一重修行需要金币 {0:#,##0}。";
        public override string DisciplineRequiredExp { get; set; } = "下一重修行需要经验 {0}。";
        public override string FameNeedSpace { get; set; } = "无法提升声望，你的背包空间不足。";
        public override string CraftingCannotStart { get; set; } = "无法制作该配方。请检查制作等级、金币、材料和背包空间。";
        public override string CraftingInterrupted { get; set; } = "制造被中断。";

        public override string CommandNotFound { get; set; } = "命令 @{0} 不存在。";
        public override string CommandFatalError { get; set; } = "严重命令错误：错误已记录，请联系管理员。";
        public override string GroupRecallNoAbility { get; set; } = "你没有天地合一的能力。";
        public override string ExtractionEnabled { get; set; } = "淬炼提取已解锁";
        public override string ExtractionLocked { get; set; } = "淬炼提取已锁定";
        public override string ExtractorNoWeapon { get; set; } = "你没有装备武器。";
        public override string ExtractorLockedHint { get; set; } = "淬炼提取功能已锁定，请输入 @ExtractorLock 解锁后重试。";
        public override string ExtractorCannotExtract { get; set; } = "无法从 {0} 中提取属性。";
        public override string ExtractorCannotApply { get; set; } = "无法应用到 {0} 上。";
        public override string ExtractorWeaponNotMaxLevel { get; set; } = "你的武器尚未达到满级。";
        public override string ExtractorNoAddedStats { get; set; } = "你的武器没有任何附加属性。";
        public override string ExtractorNoRefineStats { get; set; } = "你的武器没有任何精炼属性。";
        public override string NameChangeUnacceptable { get; set; } = "角色名称不符合规范。";
        public override string NameChangeAlreadySame { get; set; } = "你的角色名称已经是 {0}。";
        public override string NameChangeInUse { get; set; } = "该角色名称已被使用。";
        public override string CaptionChanged { get; set; } = "你的称号已更改为：{0}。";
        public override string FishingNoBait { get; set; } = "鱼饵不足。";
        public override string FishingPerfectCatch { get; set; } = "完美上钩！";
        public override string SpellNotImplemented { get; set; } = "该技能尚未实现。";
        public override string ItemUsedOnMap { get; set; } = "[{0}] 已在 {1} 使用。";
        public override string MonsterAppeared { get; set; } = "{0} 出现了。";
        public override string PlayerDiedExpWon { get; set; } = "{0} 阵亡并损失了 {1:##,##0} 点经验，{2} 获得了该经验。";
        public override string NoOne { get; set; } = "无人";
        public override string MilestoneRewardClaimed { get; set; } = "已领取里程碑奖励：{0} x{1}";
        public override string MilestoneRewardNoSpace { get; set; } = "背包空间不足，无法领取里程碑奖励。";
        public override string DollSuffix { get; set; } = "{0}的替身傀儡";
        public override string TimeOfDayCurrent { get; set; } = "当前";
        public override string TimeOfDayNext { get; set; } = "下一阶段";
        public override string TimeOfDayAfter { get; set; } = "之后";
        public override string TimeOfDayDawn { get; set; } = "黎明";
        public override string TimeOfDayDay { get; set; } = "白天";
        public override string TimeOfDayDusk { get; set; } = "黄昏";
        public override string TimeOfDayNight { get; set; } = "夜晚";
        public override string GuildLeaderRank { get; set; } = "会长";
        public override string GuildNewMemberRank { get; set; } = "新成员";
        public override string MarketMailSender { get; set; } = "寄售行";
        public override string SystemMailSender { get; set; } = "系统";
        public override string MailSubjectListingCancelled { get; set; } = "寄售已取消";
        public override string MailSubjectListingSale { get; set; } = "寄售成交";
        public override string MailSubjectItemPurchase { get; set; } = "购买物品";
        public override string MailSubjectCashShopGift { get; set; } = "商城礼物";
        public override string MailBodyListingCancelledCollect { get; set; } = "你取消了“{0}{1}”的寄售，由于无法直接接收，物品已通过邮件发送给你。";
        public override string MailBodyListingCancelledItemChanged { get; set; } = "由于物品属性变更，你的寄售已被系统取消。";
        public override string MailBodyItemPurchaseCollect { get; set; } = "你购买了“{0}{1}”，由于无法直接接收，物品已通过邮件发送给你。";
        public override string MailBodyCashShopGift { get; set; } = "{0} 在商城向你赠送了一份礼物。";
        public override string MailBodyListingSale { get; set; } = "你成功出售了一件物品\n\n买家: {0}\n物品: {1} x{2}\n单价: {3:#,##0}\n小计: {4:#,##0}\n\n手续费: {5:#,##0} ({6:p0})\n\n实际收入: {7:#,##0}";
        public override string ItemPartTag { get; set; } = " - [碎片]";
        public override string ClassWarrior { get; set; } = "战士";
        public override string ClassWizard { get; set; } = "法师";
        public override string ClassTaoist { get; set; } = "道士";
        public override string ClassAssassin { get; set; } = "刺客";
    }
}
