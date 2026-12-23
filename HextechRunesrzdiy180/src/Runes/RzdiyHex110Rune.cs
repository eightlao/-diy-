namespace HextechRunesrzdiy180;

/// <summary>回合结束时，如果没有格挡，则获得10点格挡</summary>
public sealed partial class RzdiyHex110Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task BeforeTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side != Owner.Creature.Side || Owner.Creature.IsDead || Owner.Creature.Block > 0)
		{
			return;
		}

		Flash([Owner.Creature]);
		await CreatureCmd.GainBlock(Owner.Creature, 10m, ValueProp.Unpowered, null);
	}
}
