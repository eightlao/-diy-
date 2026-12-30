namespace HextechRunesrzdiy220;

/// <summary>一代（《杀戮尖塔》1）卡牌的稀有度；决定开启「是否启用一代卡图」后叠加的外框配色。</summary>
internal enum Gen1CardRarity
{
	/// <summary>普通／特殊／诅咒：一代的卡图外框都是银灰（Special 的洞察/奇迹与 Curse 的死灵诅咒在 Wiki 里同样使用 FrameSkillCommon）。</summary>
	Common,

	/// <summary>罕见：一代的青色（Wiki BannerUncommon 主色 #64DAE3；Frame*Uncommon 平均 #99D7DB）。</summary>
	Uncommon,

	/// <summary>稀有：一代的金色（Wiki BannerRare 主色 #F6BA43；Frame*Rare 平均 #E0D391）。</summary>
	Rare
}

/// <summary>
/// 「一代卡图」名单与稀有度映射：只有明确移植自《杀戮尖塔》1 并核对过一代稀有度的牌才进表；
/// 其余卡（九种兽药卡、本体原创卡、其它模组卡）不套一代框。
/// </summary>
/// <remarks>
/// <para>判定依据（2026-12-30 核对）：</para>
/// <list type="bullet">
/// <item>我方 17 张：卡图取自 slaythespire.wiki.gg 的 *-Art.png（sts1_*.png 与 deathReaperCard.png），卡牌身份/稀有度经 Wiki 卡片页与
/// 《StS1新卡身份核对表》核对：Exhume Rare、Pressure Points Common、Ghostly Armor Uncommon、Recursion Common、Fission Rare、
/// Immolate Rare、Phantasmal Killer Rare、Seek Rare、Insight Special、Consume Uncommon、Heatsinks Uncommon、Fasting Uncommon、
/// Lesson Learned Rare、Deus Ex Machina Rare、Miracle Special、Necronomicurse Curse、Reaper Rare。</item>
/// <item>本体 HextechRunes 的 15 张自定义卡里，只有 Catalyst（催化剂，Silent Uncommon）与 Reprogram（重编程，Defect Uncommon）
/// 是一代移植：名称/效果与 Wiki 一致（费用按本体惯例各少 1，均为 0 费）、一代稀有度 Uncommon；Catalyst 卡图与 Wiki Green-Catalyst-Art.png 同源，Reprogram 卡图是重绘
/// （与 Wiki Blue-Reprogram-Art.png 不是同一张图）但卡牌身份明确仍是第一代重编程。其余 13 张（BladeWaltz/OkBoomerang/
/// FeelTheBurn/TrickMagic/WhiteHole/MikaelsBlessing/OstyWish/6 张龙魂）在一代 Wiki 没有对应卡牌，属于本体原创，不套一代框。</item>
/// <item>九张兽药卡（Qunbolong…Winstrol）是用户新增内容（ChEMBL 结构图），不是一代卡，只改无色框架、不叠加一代框。</item>
/// <item>Special（洞察、奇迹）与 Curse（死灵诅咒）在 Wiki 的卡图组成里使用 FrameSkillCommon + BannerCommon，因此按普通银灰框处理。</item>
/// </list>
/// <para>安全边界：按运行时类型精确匹配（MutableClone 仍是同一个类型），不按名称/卡图路径/ID 猜测；表外卡一律不套框。</para>
/// </remarks>
internal static class Gen1CardArtCatalog
{
	internal const string LogTag = "Gen1CardArt";

	internal const string CommonFrameMaterialPath = "res://materials/cards/banners/card_banner_common_mat.tres";
	internal const string UncommonFrameMaterialPath = "res://materials/cards/banners/card_banner_uncommon_mat.tres";
	internal const string RareFrameMaterialPath = "res://materials/cards/banners/card_banner_rare_mat.tres";

	// 颜色取自一代 Wiki 的 Frame*/Banner* 原图采样：Common 高光 #C8C8C8，Uncommon Banner 主色 #64DAE3，Rare Banner 主色 #F6BA43。
	internal const string CommonRimColor = "C8C8C8FF";
	internal const string UncommonRimColor = "64DAE3FF";
	internal const string RareRimColor = "F6BA43FF";

	private static readonly Dictionary<Type, Gen1CardRarity> Gen1Cards = new()
	{
		// —— 我方 StS1 移植卡（17 张）——
		[typeof(RzdiyHex085Card)] = Gen1CardRarity.Rare,           // 发掘 = Exhume（Ironclad Rare Skill）
		[typeof(RzdiyAcupointCard)] = Gen1CardRarity.Common,       // 点穴 = Pressure Points（Watcher Common Skill）
		[typeof(RzdiyGhostlyArmorCard)] = Gen1CardRarity.Uncommon, // 幽灵铠甲 = Ghostly Armor（Ironclad Uncommon Skill）
		[typeof(RzdiyRecursionCard)] = Gen1CardRarity.Common,      // 递归 = Recursion（Defect Common Skill）
		[typeof(RzdiyFissionCard)] = Gen1CardRarity.Rare,          // 裂变 = Fission（Defect Rare Skill）
		[typeof(RzdiyImmolateCard)] = Gen1CardRarity.Rare,         // 燔祭 = Immolate（Ironclad Rare Attack）
		[typeof(RzdiyPhantomKillerCard)] = Gen1CardRarity.Rare,    // 幻影杀手 = Phantasmal Killer（Silent Rare Skill）
		[typeof(RzdiySeekCard)] = Gen1CardRarity.Rare,             // 搜寻 = Seek（Defect Rare Skill）
		[typeof(RzdiyInsightCard)] = Gen1CardRarity.Common,        // 洞察 = Insight（Colorless Special Skill → 一代 Common 框）
		[typeof(RzdiyConsumeCard)] = Gen1CardRarity.Uncommon,      // 耗尽 = Consume（Defect Uncommon Skill）
		[typeof(RzdiyHex129Card)] = Gen1CardRarity.Uncommon,       // 散热片 = Heatsinks（Defect Uncommon Power）
		[typeof(RzdiyHex135Card)] = Gen1CardRarity.Uncommon,       // 斋戒 = Fasting（Watcher Uncommon Power）
		[typeof(RzdiyLessonLearnedCard)] = Gen1CardRarity.Rare,    // 勤学精进 = Lesson Learned（Watcher Rare Attack）
		[typeof(DeusExMachinaCard)] = Gen1CardRarity.Rare,         // 机械降神 = Deus Ex Machina（Watcher Rare Skill）
		[typeof(MiracleCard)] = Gen1CardRarity.Common,             // 奇迹 = Miracle（Colorless Special Skill → 一代 Common 框）
		[typeof(RzdiyNecronomicurseCard)] = Gen1CardRarity.Common, // 死灵诅咒 = Necronomicurse（Curse → 一代 Common 框）
		[typeof(DeathReaperCard)] = Gen1CardRarity.Rare,           // 死亡收割 = Reaper（Ironclad Rare Attack）

		// —— 本体 HextechRunes 的 StS1 移植卡（2 张）——
		[typeof(CatalystCard)] = Gen1CardRarity.Uncommon,          // 催化剂 = Catalyst（Silent Uncommon Skill）
		[typeof(ReprogramCard)] = Gen1CardRarity.Uncommon,         // 重编程 = Reprogram（Defect Uncommon Skill）
	};

	/// <summary>一代卡类型 → 一代稀有度（只读；供离线核对与日志排查）。</summary>
	internal static IReadOnlyDictionary<Type, Gen1CardRarity> Cards => Gen1Cards;

	/// <summary>按运行时类型精确查一代稀有度；表外卡返回 false（不套框）。</summary>
	internal static bool TryGetRarity(CardModel card, out Gen1CardRarity rarity)
	{
		return Gen1Cards.TryGetValue(card.GetType(), out rarity);
	}

	/// <summary>一代 Rare/Uncommon 的卡图外框复用原版横幅/边框材质（普通灰 / 罕见青 / 稀有金），只加载、不修改原材质。</summary>
	internal static string ArtFrameMaterialPath(Gen1CardRarity rarity)
	{
		return rarity switch
		{
			Gen1CardRarity.Uncommon => UncommonFrameMaterialPath,
			Gen1CardRarity.Rare => RareFrameMaterialPath,
			_ => CommonFrameMaterialPath
		};
	}

	/// <summary>外框描边颜色（一代 Wiki 采样色，RRGGBBAA）。</summary>
	internal static string RimColorHex(Gen1CardRarity rarity)
	{
		return rarity switch
		{
			Gen1CardRarity.Uncommon => UncommonRimColor,
			Gen1CardRarity.Rare => RareRimColor,
			_ => CommonRimColor
		};
	}
}
