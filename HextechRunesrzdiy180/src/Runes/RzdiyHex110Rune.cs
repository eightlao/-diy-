namespace HextechRunesrzdiy180;

/// <summary>「自动防御」（通用）：回合结束时，如果没有格挡，获得 10 点格挡。</summary>
public sealed class RzdiyHex110Rune : PackHexRune
{
	private const decimal TurnEndBlock = 10m;

	public override async Task BeforeTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side != Owner.Creature.Side || Owner.Creature.IsDead || Owner.Creature.Block > 0)
		{
			return;
		}

		Flash();
		await CreatureCmd.GainBlock(Owner.Creature, TurnEndBlock, ValueProp.Unpowered, null);
	}
}
