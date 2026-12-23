namespace HextechRunesrzdiy180;

/// <summary>回合结束时弃置你的所有手牌，你所有耗能为二的牌耗能减一</summary>
public sealed partial class RzdiyHex046Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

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

	// “耗能为二的牌”：按牌的当前基础耗能（含升级、不含本回合等临时修正）判定为 2；
	// 再在当前费用上减 1（已有临时减费时不会反而加费）。
	public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
	{
		modifiedCost = originalCost;
		if (card.Owner != Owner
			|| card.EnergyCost.CostsX
			|| originalCost <= 0m
			|| card.EnergyCost.GetWithModifiers(CostModifiers.None) != 2)
		{
			return false;
		}

		modifiedCost = originalCost - 1m;
		return true;
	}
}
