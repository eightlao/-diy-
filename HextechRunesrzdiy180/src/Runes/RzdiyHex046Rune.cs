namespace HextechRunesrzdiy180;

/// <summary>「蛇咬是错的」（通用）：自己的回合结束时丢弃所有手牌；耗能为 2 的牌耗能减 1。</summary>
public sealed class RzdiyHex046Rune : PackHexRune
{
	private const int ReducedCost = 2;

	public override async Task BeforeTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side != Owner.Creature.Side || Owner.Creature.IsDead || Owner.Creature.CombatState == null)
		{
			return;
		}

		List<CardModel> hand = PileType.Hand.GetPile(Owner).Cards.ToList();
		if (hand.Count == 0)
		{
			return;
		}

		Flash();
		await CardCmd.Discard(choiceContext, hand);
	}

	// 是否为 2 按牌自身的耗能（含升级）判断，再从当前耗能里减 1，这样已有的临时减费仍然有效。
	public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
	{
		modifiedCost = originalCost;
		if (card.Owner != Owner
			|| card.EnergyCost.CostsX
			|| originalCost <= 0m
			|| card.EnergyCost.GetWithModifiers(CostModifiers.None) != ReducedCost)
		{
			return false;
		}

		modifiedCost = originalCost - 1m;
		return true;
	}
}
