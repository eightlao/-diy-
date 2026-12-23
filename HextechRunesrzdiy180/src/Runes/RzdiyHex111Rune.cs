namespace HextechRunesrzdiy180;

/// <summary>回合开始时获得一层脆弱，回合结束时获得16格档</summary>
public sealed partial class RzdiyHex111Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner || Owner.Creature.IsDead)
		{
			return;
		}

		Flash([Owner.Creature]);
		await PowerCmd.Apply<FrailPower>(choiceContext, Owner.Creature, 1m, null, null);
	}

	public override async Task BeforeTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side != Owner.Creature.Side || Owner.Creature.IsDead)
		{
			return;
		}

		await CreatureCmd.GainBlock(Owner.Creature, 16m, ValueProp.Unpowered, null);
	}
}
