namespace HextechRunesrzdiy180;

// CardKeywordOrder 把 Eternal 排在说明之后；但 018 要求「永恒词条放最顶上」。
// 只对 RzdiyNecronomicurseCard 的最终描述做一次重排，其他卡的正常顺序不动。
[HarmonyPatch]
[PackPatch("rune.rdziy-018.necro-eternal-top", "死灵诅咒：永恒词条置顶", Hexes = [typeof(RzdiyHex018Rune)])]
internal static class RzdiyNecronomicurseEternalTopPatch
{
	private static readonly MethodInfo? CardTextMethod = typeof(CardModel).Assembly
		.GetType("MegaCrit.Sts2.Core.Entities.Cards.CardKeywordExtensions")
		?.GetMethod("GetCardText", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

	[HarmonyTargetMethod]
	private static MethodBase? TargetMethod()
	{
		return typeof(CardModel).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
			.FirstOrDefault(static m => m.Name == "GetDescriptionForPile" && m.GetParameters().Length == 3);
	}

	[HarmonyPostfix]
	private static void Postfix(CardModel __instance, ref string __result)
	{
		try
		{
			if (__instance is not RzdiyNecronomicurseCard || string.IsNullOrEmpty(__result))
			{
				return;
			}

			string eternalText = CardTextMethod?.Invoke(null, new object[] { CardKeyword.Eternal }) as string ?? string.Empty;
			if (eternalText.Length == 0)
			{
				return;
			}

			string[] lines = __result.Split('\n');
			if (lines.Length <= 1 || lines[^1] != eternalText)
			{
				return;
			}

			__result = eternalText + "\n" + string.Join("\n", lines, 0, lines.Length - 1);
		}
		catch
		{
			// 文本排序失败绝不阻塞卡面显示；退回游戏默认顺序。
		}
	}
}

/// <summary>
/// 018「死灵诅咒」：STS1 Necronomicurse 的 1:1 移植。不能被打出；当这张牌被消耗时，将其返还到你的手牌。
/// 文本对齐 StS1 原版：「不能被打出。这个诅咒无法逃脱。」另加 StS2「永恒」词条（无法移除/变化），
/// 并用 Harmony 把自动生成的「永恒。」行从末尾移到最顶上（CardKeywordOrder 默认把它排在说明之后）。
/// </summary>
public sealed class RzdiyNecronomicurseCard : HextechOwnerPoolTokenCard
{
	private const string NecronomicursePortraitPath = "res://HextechRunesrzdiy180/images/cards/sts1_necronomicurse_art.png";

	public override string PortraitPath => NecronomicursePortraitPath;

	public override int MaxUpgradeLevel => 0;

	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Eternal, CardKeyword.Unplayable];

	public RzdiyNecronomicurseCard()
		: base(-1, CardType.Curse, CardRarity.Curse, TargetType.None, shouldShowInCardLibrary: true)
	{
	}

	public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
	{
		// 2026-12-22 round130：不再要求此刻 Pile==Exhaust。其它消耗时效果可能先跑并把牌打了/移到弃牌堆
		// （如 130「所有牌被消耗时会再打出一次」的 AutoPlay / 125 的结算顺序）。只要它还在战斗里且没回到手，
		// 就按 STS1 Necronomicurse 语义补回手牌；已回手则跳过，避免重复 Add。
		if (!ReferenceEquals(card, this)
			|| Owner == null
			|| Owner.Creature.IsDead
			|| card.Pile == null
			|| card.Pile.Type == PileType.Hand)
		{
			return;
		}

		// STS1：Necronomicurse 被消耗时即刻回到手牌（可被再次消耗，反复触发）。
		await CardPileCmd.Add(this, PileType.Hand);
	}
}
