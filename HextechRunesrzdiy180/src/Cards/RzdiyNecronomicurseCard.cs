namespace HextechRunesrzdiy180;

/// <summary>「死灵诅咒」：不能被打出，被消耗时回到手牌。移植自《杀戮尖塔》的 Necronomicurse，用永恒表示它无法移除。</summary>
public sealed class RzdiyNecronomicurseCard : HextechOwnerPoolTokenCard
{
	public override string PortraitPath => PackAssets.CardImages + "sts1_necronomicurse_art.png";

	public override int MaxUpgradeLevel => 0;

	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Eternal, CardKeyword.Unplayable];

	public RzdiyNecronomicurseCard()
		: base(-1, CardType.Curse, CardRarity.Curse, TargetType.None, shouldShowInCardLibrary: true)
	{
	}

	public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
	{
		// 不要求它此刻还在消耗牌堆：其他「消耗时」效果可能先结算，已经把它移到了别处。
		if (card == this
			&& Owner.Creature.IsAlive
			&& Pile is { } pile
			&& pile.Type != PileType.Hand)
		{
			await CardPileCmd.Add(this, PileType.Hand);
		}
	}

	/// <summary>原版把「永恒」排在说明之后，这张牌要放在最上面。</summary>
	[HarmonyPatch]
	[PackPatch("ui.necronomicurse-eternal-first", "死灵诅咒的「永恒」显示在最上面", Hexes = [typeof(RzdiyHex018Rune)], Optional = true)]
	private static class EternalFirstPatch
	{
		/// <summary>公开的重载都会转到这个私有重载；它的参数里有私有枚举，只能按参数个数找。</summary>
		[HarmonyTargetMethod]
		private static MethodBase TargetMethod()
		{
			return AccessTools.FirstMethod(typeof(CardModel), static method => method.Name == "GetDescriptionForPile" && method.GetParameters().Length == 3);
		}

		[HarmonyPostfix]
		private static void Postfix(CardModel __instance, ref string __result)
		{
			if (__instance is not RzdiyNecronomicurseCard
				|| VanillaMembers.GetKeywordCardText?.Invoke(null, [CardKeyword.Eternal]) is not string eternal
				|| !__result.EndsWith("\n" + eternal, StringComparison.Ordinal))
			{
				return;
			}

			__result = eternal + "\n" + __result[..^(eternal.Length + 1)];
		}
	}
}
