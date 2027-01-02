using static HextechRunes.HextechRarityTier;
using static HextechRunes.PlayerRuneCharacterPool;

namespace HextechRunesrzdiy220;

internal static partial class PackCatalog
{
	// 顺序就是登记顺序，决定候选池的遍历次序；联机各端必须一致，新条目只追加到末尾。
	private static readonly PlayerRuneRegistration[] PlayerHexes =
	[
		Hex<EternalFlameRune>(Prismatic, pool: Ironclad, order: 39, tag: "STATUS"), // 永恒之火
		Hex<ExplorerRune>(Silver), // 探索者
		Hex<RapidHuntRune>(Gold, tag: "OUTPUT"), // 极速追杀
		Hex<RareTreasureRune>(Prismatic, tag: "ECONOMY"), // 稀世珍宝
		Hex<InfectedPrismRune>(Gold, tag: "MULTIPLAYER"), // 感染棱柱
		Hex<BottledStormRune>(Gold, tag: "RESOURCE"), // 瓶装旋风与火焰与闪电
		Hex<LimitBreakRune>(Prismatic, pool: Ironclad, order: 40, tag: "OUTPUT"), // 突破极限
		Hex<RainbowReleaseRune>(Gold, pool: Defect, order: 40, tag: "ORB"), // 彩虹释放
		Hex<NinjutsuTrainingRune>(Gold, pool: Silent, order: 34, tag: "SHIV"), // 忍术修炼
		Hex<TrueNineDragonPowerRune>(Gold, tag: "STACKING"), // 真·九龙之力
		Hex<ImbuedTrioRune>(Prismatic), // 注能！注能！注能！
		Hex<HarmonicResonanceRune>(Silver, tag: "MULTIPLAYER"), // 同协共振
		Hex<DivineResonanceRune>(Gold, tag: "MULTIPLAYER"), // 神圣共鸣
		Hex<EternalEchoRune>(Prismatic, tag: "MULTIPLAYER"), // 永恒回响
		Hex<SacredBarkRune>(Silver, tag: "RESOURCE"), // 神圣树皮
		Hex<DeathReaperRune>(Silver, pool: Ironclad, order: 41, tag: "OUTPUT"), // 死亡收割
		Hex<ChosenCheeseRune>(Gold, tag: "SURVIVAL"), // 芝士！
		Hex<CalamityMageRune>(Prismatic, pool: Necrobinder, order: 39, tag: "SUMMON"), // 天灾法师
		Hex<ExperimentSubjectRune>(Prismatic, tag: "STACKING"), // 实验体
		Hex<MillenniumNecklaceRune>(Silver, tag: "RESOURCE"), // 千年首饰
		Hex<MillenniumEyeRune>(Silver, tag: "RESOURCE"), // 千年眼
		Hex<MillenniumStaffRune>(Silver, tag: "SURVIVAL"), // 千年锡杖
		Hex<GoldRichesRune>(Gold, tag: "ECONOMY"), // 金币灿灿
		Hex<VakuuContractRune>(Prismatic, tag: "RANDOM"), // 瓦库的契约
		Hex<BombardierRune>(Gold, tag: "OUTPUT"), // 炸弹人
		Hex<ThrashUpgradeRune>(Prismatic, pool: Ironclad, order: 42, tag: "OUTPUT"), // 升级：痛殴
		Hex<ClearConscienceRune>(Silver, tag: "STATUS"), // 问心无愧
		Hex<ChampionBeltRune>(Silver), // 冠军腰带

		Hex<RzdiyHex001Rune>(Silver, pool: Defect), // 耗尽
		Hex<RzdiyHex002Rune>(Gold, pool: Ironclad), // 最佳队友
		Hex<RzdiyHex003Rune>(Gold, pool: Silent), // 最佳队友
		Hex<RzdiyHex004Rune>(Gold, pool: Defect), // 最佳队友
		Hex<RzdiyHex005Rune>(Gold, pool: Regent), // 最佳队友
		Hex<RzdiyHex006Rune>(Gold, pool: Necrobinder), // 最佳队友
		Hex<RzdiyHex007Rune>(Silver, pool: Ironclad), // 不愈之伤
		Hex<RzdiyHex008Rune>(Silver), // 隐秘之袍
		Hex<RzdiyHex009Rune>(Silver), // 一对手摇鼓
		Hex<RzdiyHex010Rune>(Prismatic), // 死亡证明
		Hex<RzdiyHex011Rune>(Silver), // 裂变
		Hex<RzdiyHex012Rune>(Silver), // 谜之药剂
		Hex<RzdiyHex013Rune>(Silver, pool: Silent), // 奇巧？
		Hex<RzdiyHex014Rune>(Silver, pool: Ironclad), // 打击？
		Hex<RzdiyHex015Rune>(Gold, pool: Regent), // 恶魔之力！
		Hex<RzdiyHex016Rune>(Silver, pool: Regent), // 紧急降落
		Hex<RzdiyHex017Rune>(Silver), // 鸟面瓮
		Hex<RzdiyHex018Rune>(Silver), // 死灵之书
		Hex<RzdiyHex019Rune>(Silver), // 诅咒屏障
		Hex<RzdiyHex020Rune>(Silver), // 巫毒娃娃+
		Hex<RzdiyHex021Rune>(Prismatic, pool: Regent), // 寰宇之王
		Hex<RzdiyHex022Rune>(Prismatic, pool: Ironclad), // 升级：欺凌
		Hex<RzdiyHex023Rune>(Silver), // 勤学精进
		Hex<RzdiyHex024Rune>(Silver), // 好奇
		Hex<RzdiyHex025Rune>(Prismatic), // 瓦库的收藏
		Hex<RzdiyHex026Rune>(Silver), // 异蛇精华
		Hex<RzdiyHex027Rune>(Silver), // 异蛇教徒
		Hex<RzdiyHex028Rune>(Silver), // 机械降神
		Hex<RzdiyHex029Rune>(Silver, pool: Regent), // 升级：新生之喜
		Hex<RzdiyHex030Rune>(Silver), // 柠檬
		Hex<RzdiyHex031Rune>(Gold, pool: Defect), // 灰电平衡
		Hex<RzdiyHex032Rune>(Silver), // 淬白
		Hex<RzdiyHex033Rune>(Silver), // 交锋
		Hex<RzdiyHex034Rune>(Gold), // 飞镖型护盾
		Hex<RzdiyHex035Rune>(Gold, pool: Defect), // 偏差认知
		Hex<RzdiyHex037Rune>(Silver), // 古怪的武器匣
		Hex<RzdiyHex038Rune>(Silver), // 古怪的破背包
		Hex<RzdiyHex039Rune>(Silver), // 古怪的旧机箱
		// 只由三件「古怪的」海克斯合成，不进选择池。
		Hex<RzdiyHex040Rune>(Gold, flags: PlayerRuneFlags.SelectionExcluded), // 幸运方块
		Hex<RzdiyHex041Rune>(Silver, pool: Silent), // 弱击
		Hex<RzdiyHex043Rune>(Prismatic), // 超前消费
		Hex<RzdiyHex045Rune>(Silver), // 蛇咬是对的
		Hex<RzdiyHex046Rune>(Silver), // 蛇咬是错的
		Hex<RzdiyHex047Rune>(Gold), // 谁选的硫磺！
		Hex<RzdiyHex049Rune>(Gold, pool: Defect), // 机械动力
		Hex<RzdiyHex050Rune>(Gold, pool: Defect), // 全神贯注
		Hex<RzdiyHex051Rune>(Gold), // 压片战争
		Hex<RzdiyHex052Rune>(Gold), // 农夫乐事
		Hex<RzdiyHex053Rune>(Prismatic), // 裂变：棱彩阶
		Hex<RzdiyHex054Rune>(Silver), // 古地树实
		Hex<RzdiyHex055Rune>(Gold), // 你强化不过我（联机，金）
		Hex<RzdiyHex056Rune>(Prismatic), // 西西弗斯
		Hex<RzdiyHex057Rune>(Gold), // 恶性畸变
		Hex<RzdiyHex058Rune>(Gold), // 回收利用
		Hex<RzdiyHex059Rune>(Silver, pool: Defect), // 碎渣工艺
		Hex<RzdiyHex060Rune>(Silver, pool: Defect), // 核心充能
		Hex<RzdiyHex061Rune>(Gold, pool: Defect), // 离子聚变
		Hex<RzdiyHex062Rune>(Gold), // 宝藏发掘
		Hex<RzdiyHex063Rune>(Silver), // 巨型产业
		Hex<RzdiyHex064Rune>(Silver), // 奇异果
		Hex<RzdiyHex065Rune>(Prismatic, pool: Silent), // 蛇吞象
		Hex<RzdiyHex066Rune>(Silver), // 超立方体
		Hex<RzdiyHex067Rune>(Silver, pool: Ironclad), // 符文立方体
		Hex<RzdiyHex068Rune>(Gold), // 创造与匕首
		Hex<RzdiyHex069Rune>(Gold), // 悬赏令
		Hex<RzdiyHex070Rune>(Gold), // 当头棒喝
		Hex<RzdiyHex071Rune>(Silver), // 真·铁斩波
		Hex<RzdiyHex072Rune>(Gold), // 联谊之火
		Hex<RzdiyHex073Rune>(Silver), // 飞翔之火
		Hex<RzdiyHex074Rune>(Prismatic), // 回溯之火
		Hex<RzdiyHex075Rune>(Silver), // 原初回归
		Hex<RzdiyHex076Rune>(Gold), // 有形幸运
		Hex<RzdiyHex077Rune>(Gold), // 分裂金币
		Hex<RzdiyHex078Rune>(Silver), // 分裂银币
		Hex<RzdiyHex079Rune>(Silver), // 化作尘泥
		Hex<RzdiyHex080Rune>(Gold), // 生姜与芜菁
		Hex<RzdiyHex081Rune>(Silver), // 棱镜碎片
		Hex<RzdiyHex082Rune>(Gold), // 棱光残块
		Hex<RzdiyHex083Rune>(Prismatic), // 多彩结晶
		Hex<RzdiyHex084Rune>(Gold, pool: Regent), // 唤星
		Hex<RzdiyHex085Rune>(Silver), // 发掘
		Hex<RzdiyHex086Rune>(Silver, pool: Necrobinder), // 石化骨骼
		Hex<RzdiyHex087Rune>(Silver), // 纯洁
		Hex<RzdiyHex088Rune>(Prismatic, pool: Necrobinder), // 美味排骨汤
		Hex<RzdiyHex089Rune>(Gold), // 清仓大甩卖
		Hex<RzdiyHex090Rune>(Prismatic, pool: Defect), // 升级：启动流程
		Hex<RzdiyHex091Rune>(Silver), // 功能饮料
		Hex<RzdiyHex092Rune>(Prismatic), // 登神长阶
		Hex<RzdiyHex093Rune>(Prismatic), // 弑神者
		Hex<RzdiyHex094Rune>(Prismatic), // 尖端发明家
		Hex<RzdiyHex096Rune>(Gold), // 安东尼的怨恨
		Hex<RzdiyHex097Rune>(Gold, pool: Necrobinder), // 生不如死
		Hex<RzdiyHex098Rune>(Gold, pool: Silent), // 死期将至
		Hex<RzdiyHex099Rune>(Silver), // 次品淘汰
		Hex<RzdiyHex100Rune>(Silver), // 暗淡多面体
		Hex<RzdiyHex101Rune>(Silver), // 耀变结晶
		Hex<RzdiyHex102Rune>(Silver, pool: Defect), // 史莱姆核心
		Hex<RzdiyHex103Rune>(Silver, pool: Regent), // 虚冕
		Hex<RzdiyHex104Rune>(Silver, pool: Necrobinder), // 空无之魂
		Hex<RzdiyHex105Rune>(Silver), // 无尽刀刃
		Hex<RzdiyHex106Rune>(Silver, pool: Silent), // 虚弱戳击
		Hex<RzdiyHex107Rune>(Gold, pool: Ironclad), // 巨噬
		Hex<RzdiyHex108Rune>(Silver), // 命运占卜
		Hex<RzdiyHex109Rune>(Gold), // 备用药剂
		Hex<RzdiyHex110Rune>(Silver), // 自动防御
		Hex<RzdiyHex111Rune>(Gold), // 弱化防御
		Hex<RzdiyHex112Rune>(Silver), // 小屋子
		Hex<RzdiyHex113Rune>(Silver), // 融合之锤
		Hex<RzdiyHex114Rune>(Silver), // 咖啡杯
		Hex<RzdiyHex115Rune>(Silver), // 会员卡
		Hex<RzdiyHex116Rune>(Silver), // 贪婪戒指
		Hex<RzdiyHex117Rune>(Silver), // 诅咒项链
		Hex<RzdiyHex118Rune>(Silver), // 符文圆顶
		Hex<RzdiyHex119Rune>(Gold), // 孤注一掷
		Hex<RzdiyHex122Rune>(Silver), // 魔方
		Hex<RzdiyHex123Rune>(Silver), // 再来一杯
		Hex<RzdiyHex127Rune>(Gold), // 撵轧
		Hex<RzdiyHex129Rune>(Silver, pool: Defect), // 散热片
		Hex<RzdiyHex130Rune>(Prismatic, pool: Necrobinder), // 恶灵咆哮
		Hex<RzdiyHex131Rune>(Silver, pool: Silent), // 整备完毕
		Hex<RzdiyHex132Rune>(Silver, pool: Necrobinder), // 重叠之灵
		Hex<RzdiyHex133Rune>(Silver), // 礼炮齐鸣
		Hex<RzdiyHex134Rune>(Silver, pool: Silent), // 极速翻滚
		Hex<RzdiyHex135Rune>(Silver), // 斋戒
		Hex<RzdiyHex136Rune>(Silver, pool: Ironclad), // 凶煞
		Hex<RzdiyHex137Rune>(Gold, pool: Ironclad), // 鬼神
		Hex<RzdiyHex138Rune>(Prismatic, pool: Ironclad), // 恐暴
		Hex<RzdiyHex139Rune>(Gold), // 强力护盾
		Hex<RzdiyHex141Rune>(Silver, pool: Silent), // 砺刃
		Hex<RzdiyHex142Rune>(Gold, pool: Silent), // 剐鳞
		Hex<RzdiyHex143Rune>(Prismatic, pool: Silent), // 升级：刀刃陷阱
		Hex<RzdiyHex144Rune>(Gold), // 升级：瓦皮
		Hex<RzdiyHex145Rune>(Gold), // 能量汲取
		Hex<RzdiyHex147Rune>(Gold, flags: PlayerRuneFlags.Disabled), // 冥想（默认禁用，可在配置菜单手动开启）
		Hex<RzdiyHex148Rune>(Prismatic), // 升级：钢笔尖
		Hex<RzdiyHex149Rune>(Prismatic, pool: Fool), // 无限
		Hex<RzdiyHex055SoloRune>(Silver), // 你强化不过我（仅单人）

		// round185（0.1.0 · HextechRunesrzdiy220）：新增 39 个海克斯——玩家 29 个。
		Hex<RzdiyHex150Rune>(Silver), // 涅奥的遗产
		Hex<RzdiyHex151Rune>(Silver), // 咬人队友（≥3 人联机）
		Hex<RzdiyHex152Rune>(Gold), // 盲人按摩
		Hex<RzdiyHex153Rune>(Gold, pool: Ironclad), // 屹然不动
		Hex<RzdiyHex154Rune>(Gold, pool: Ironclad), // 升级：彼岸咆哮
		Hex<RzdiyHex155Rune>(Gold, pool: Regent), // 升级：轰击
		Hex<RzdiyHex156Rune>(Silver), // 亡者行军
		Hex<RzdiyHex157Rune>(Gold, pool: Silent), // 预备毒药
		Hex<RzdiyHex158Rune>(Gold, pool: Necrobinder), // 不朽
		Hex<RzdiyHex159Rune>(Prismatic, pool: Defect), // 高效电容
		Hex<RzdiyHex160Rune>(Gold, pool: Necrobinder), // 亡魂唤起
		Hex<RzdiyHex161Rune>(Prismatic, pool: Ironclad), // 升级：完美打击
		Hex<RzdiyHex162Rune>(Silver, pool: Ironclad), // 鞭尸（升级：肉盾）
		Hex<RzdiyHex163Rune>(Gold, pool: Defect), // 同化
		Hex<RzdiyHex164Rune>(Prismatic, pool: Silent), // 升级：幽魂形态
		Hex<RzdiyHex173Rune>(Silver, pool: Silent), // 毒蛇之吻
		Hex<RzdiyHex174Rune>(Silver, pool: Fool), // 悲伤手风琴
		Hex<RzdiyHex175Rune>(Gold, pool: Fool), // 最佳队友
		Hex<RzdiyHex176Rune>(Gold, pool: Fool), // 嘹亮号
		Hex<RzdiyHex177Rune>(Gold, pool: Fool), // 同盟乐曲
		Hex<RzdiyHex178Rune>(Gold, pool: Fool), // 瞄准——
		Hex<RzdiyHex179Rune>(Silver, pool: Fool), // 伸展运动
		Hex<RzdiyHex180Rune>(Gold, pool: Defect), // 递归
		Hex<RzdiyHex181Rune>(Silver, pool: Defect), // 裂变
		Hex<RzdiyHex182Rune>(Silver, pool: Ironclad), // 燔祭
		Hex<RzdiyHex183Rune>(Silver), // 幻影杀手
		Hex<RzdiyHex184Rune>(Silver), // 搜寻
		Hex<RzdiyHex187Rune>(Prismatic), // 同生共死（联机）
		Hex<RzdiyHex188Rune>(Gold), // 五重战神
	];

	private static readonly Dictionary<Type, PlayerRuneCharacterPool?> CharacterPools =
		PlayerHexes.ToDictionary(static hex => hex.Type, static hex => hex.CharacterPool);

	private static PlayerRuneRegistration Hex<TRune>(
		HextechRarityTier rarity,
		PlayerRuneCharacterPool? pool = null,
		int order = 0,
		string tag = "COMPREHENSIVE",
		PlayerRuneFlags flags = PlayerRuneFlags.None)
		where TRune : HextechRelicBase
	{
		return new PlayerRuneRegistration(typeof(TRune), rarity, flags, pool, order, tag);
	}
}
