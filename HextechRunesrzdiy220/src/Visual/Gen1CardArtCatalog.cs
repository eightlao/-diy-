namespace HextechRunesrzdiy220;

/// <summary>一代（《杀戮尖塔》1）卡牌的稀有度；决定标题横幅与底部框的配色。</summary>
internal enum Gen1CardRarity
{
	/// <summary>普通／基础／特殊／诅咒：一代使用银灰边框与 BannerCommon。</summary>
	Common,

	/// <summary>罕见：一代青色框与 BannerUncommon。</summary>
	Uncommon,

	/// <summary>稀有：一代金色框与 BannerRare。</summary>
	Rare
}

/// <summary>一代卡牌的角色色：决定卡面底色与边框/背景的配色（红/绿/蓝/紫/灰/诅咒）。</summary>
internal enum Gen1CardColor
{
	Ironclad,
	Silent,
	Defect,
	Watcher,
	Colorless,
	Curse
}

/// <summary>一张一代卡牌的外观档案：角色色（背景/底色）与稀有度（边框/横幅）。类型取运行时 CardType。</summary>
internal readonly record struct Gen1CardStyle(Gen1CardColor Color, Gen1CardRarity Rarity);

/// <summary>
/// 「一代卡图」名单、角色色与稀有度映射，以及对应的真实一代素材路径。
/// 只有明确移植自《杀戮尖塔》1 并核对过一代身份/角色/稀有度的牌才进表；其余卡（九种兽药卡、本体原创卡、其它模组卡）不套一代外观。
/// </summary>
/// <remarks>
/// <para>素材来自 slaythespire.wiki.gg 的一代卡面分层原图：<c>Bg&lt;Type&gt;&lt;Color&gt;.png</c>（角色底色背景）、
/// <c>Frame&lt;Type&gt;&lt;Rarity&gt;.png</c>（技能/攻击/能力框与底部类型牌）、<c>Banner&lt;Rarity&gt;.png</c>（标题丝带）。
/// 资源放在 <c>assets/images/gen1/</c>：背景/边框裁切为 300×422 卡面层，横幅保留两侧伸出的丝带（324×76）；
/// 运行时按 <see cref="Gen1CardArtOverlay"/> 的固定卡面坐标叠放，不使用任何 StS2 材质染色或自绘圆角描边。</para>
/// <para>稀有度/角色核对（2026-12-30）：我方 17 张 + 本体 Catalyst（绿/罕见/技能）与 Reprogram（蓝/罕见/技能）。
/// 死灵诅咒（Curse）使用一代 <c>BgCurse.png</c> + <c>FrameSkillCommon.png</c> + <c>BannerCommon.png</c>；
/// 洞察/奇迹（Colorless Special Skill）使用无色技能框与普通横幅；其余逐张见下表注释。</para>
/// <para>安全边界：按运行时类型精确匹配（MutableClone 仍是同一个类型），不按名称/卡图路径/ID 猜测；表外卡一律不套外观。</para>
/// </remarks>
internal static class Gen1CardArtCatalog
{
	internal const string LogTag = "Gen1CardArt";

	private static readonly Dictionary<Type, Gen1CardStyle> Gen1Cards = new()
	{
		// —— 我方 StS1 移植卡（17 张）——
		[typeof(RzdiyHex085Card)] = new(Gen1CardColor.Ironclad, Gen1CardRarity.Rare),          // 发掘 = Exhume（Ironclad Rare Skill）
		[typeof(RzdiyAcupointCard)] = new(Gen1CardColor.Watcher, Gen1CardRarity.Common),      // 点穴 = Pressure Points（Watcher Common Skill）
		[typeof(RzdiyGhostlyArmorCard)] = new(Gen1CardColor.Ironclad, Gen1CardRarity.Uncommon), // 幽灵铠甲 = Ghostly Armor（Ironclad Uncommon Skill）
		[typeof(RzdiyRecursionCard)] = new(Gen1CardColor.Defect, Gen1CardRarity.Common),       // 递归 = Recursion（Defect Common Skill）
		[typeof(RzdiyFissionCard)] = new(Gen1CardColor.Defect, Gen1CardRarity.Rare),           // 裂变 = Fission（Defect Rare Skill）
		[typeof(RzdiyImmolateCard)] = new(Gen1CardColor.Ironclad, Gen1CardRarity.Rare),        // 燔祭 = Immolate（Ironclad Rare Attack）
		[typeof(RzdiyPhantomKillerCard)] = new(Gen1CardColor.Silent, Gen1CardRarity.Rare),     // 幻影杀手 = Phantasmal Killer（Silent Rare Skill）
		[typeof(RzdiySeekCard)] = new(Gen1CardColor.Defect, Gen1CardRarity.Rare),              // 搜寻 = Seek（Defect Rare Skill）
		[typeof(RzdiyInsightCard)] = new(Gen1CardColor.Colorless, Gen1CardRarity.Common),      // 洞察 = Insight（Colorless Special Skill → Common 框）
		[typeof(RzdiyConsumeCard)] = new(Gen1CardColor.Defect, Gen1CardRarity.Uncommon),       // 耗尽 = Consume（Defect Uncommon Skill）
		[typeof(RzdiyHex129Card)] = new(Gen1CardColor.Defect, Gen1CardRarity.Uncommon),        // 散热片 = Heatsinks（Defect Uncommon Power）
		[typeof(RzdiyHex135Card)] = new(Gen1CardColor.Watcher, Gen1CardRarity.Uncommon),       // 斋戒 = Fasting（Watcher Uncommon Power）
		[typeof(RzdiyLessonLearnedCard)] = new(Gen1CardColor.Watcher, Gen1CardRarity.Rare),    // 勤学精进 = Lesson Learned（Watcher Rare Attack）
		[typeof(DeusExMachinaCard)] = new(Gen1CardColor.Watcher, Gen1CardRarity.Rare),          // 机械降神 = Deus Ex Machina（Watcher Rare Skill）
		[typeof(MiracleCard)] = new(Gen1CardColor.Colorless, Gen1CardRarity.Common),            // 奇迹 = Miracle（Colorless Special Skill → Common 框）
		[typeof(RzdiyNecronomicurseCard)] = new(Gen1CardColor.Curse, Gen1CardRarity.Common),    // 死灵诅咒 = Necronomicurse（Curse → BgCurse + Common 技能框/横幅）
		[typeof(DeathReaperCard)] = new(Gen1CardColor.Ironclad, Gen1CardRarity.Rare),           // 死亡收割 = Reaper（Ironclad Rare Attack）

		// —— 本体 HextechRunes 的 StS1 移植卡（2 张）——
		[typeof(CatalystCard)] = new(Gen1CardColor.Silent, Gen1CardRarity.Uncommon),            // 催化剂 = Catalyst（Silent Uncommon Skill）
		[typeof(ReprogramCard)] = new(Gen1CardColor.Defect, Gen1CardRarity.Uncommon),           // 重编程 = Reprogram（Defect Uncommon Skill）
	};

	/// <summary>一代外观档案（只读；供离线核对与日志排查）。</summary>
	internal static IReadOnlyDictionary<Type, Gen1CardStyle> Cards => Gen1Cards;

	/// <summary>按运行时类型精确查一代外观；表外卡返回 false。</summary>
	internal static bool TryGetStyle(CardModel card, out Gen1CardStyle style)
	{
		return Gen1Cards.TryGetValue(card.GetType(), out style);
	}

	/// <summary>按类型精确查一代外观（离线测试用）。</summary>
	internal static bool TryGetStyle(Type type, out Gen1CardStyle style)
	{
		return Gen1Cards.TryGetValue(type, out style);
	}

	internal static string BackgroundPath(CardType type, Gen1CardColor color)
	{
		return PackAssets.Gen1Images + "bg/" + BackgroundFileName(type, color);
	}

	internal static string FramePath(CardType type, Gen1CardRarity rarity)
	{
		return PackAssets.Gen1Images + "frame/" + FrameFileName(type, rarity);
	}

	internal static string BannerPath(Gen1CardRarity rarity)
	{
		return PackAssets.Gen1Images + "banner/" + BannerFileName(rarity);
	}

	internal static string BackgroundFileName(CardType type, Gen1CardColor color)
	{
		if (type == CardType.Curse || color == Gen1CardColor.Curse)
		{
			return "BgCurse.png";
		}

		return $"Bg{TypeName(type)}{ColorName(color)}.png";
	}

	internal static string FrameFileName(CardType type, Gen1CardRarity rarity)
	{
		return $"Frame{TypeName(type)}{rarity}.png";
	}

	internal static string BannerFileName(Gen1CardRarity rarity)
	{
		return $"Banner{rarity}.png";
	}

	private static string TypeName(CardType type)
	{
		return type switch
		{
			CardType.Attack => "Attack",
			CardType.Power => "Power",
			_ => "Skill"
		};
	}

	private static string ColorName(Gen1CardColor color)
	{
		return color switch
		{
			Gen1CardColor.Ironclad => "Red",
			Gen1CardColor.Silent => "Green",
			Gen1CardColor.Defect => "Blue",
			Gen1CardColor.Watcher => "Purple",
			Gen1CardColor.Colorless => "Colorless",
			Gen1CardColor.Curse => "Curse",
			_ => "Colorless"
		};
	}
}
