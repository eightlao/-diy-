namespace HextechRunesrzdiy180;

/// <summary>「弱化防御」（通用）：回合开始时获得 1 层脆弱，回合结束时获得 16 点格挡。</summary>
public sealed class RzdiyHex111Rune : PackHexRune
{
	private const decimal TurnStartFrail = 1m;
	private const decimal TurnEndBlock = 16m;

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner || Owner.Creature.IsDead)
		{
			return;
		}

		Flash();
		await PowerCmd.Apply<FrailPower>(choiceContext, Owner.Creature, TurnStartFrail, null, null);
	}

	public override async Task BeforeTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side == Owner.Creature.Side && !Owner.Creature.IsDead)
		{
			await CreatureCmd.GainBlock(Owner.Creature, TurnEndBlock, ValueProp.Unpowered, null);
		}
	}
}
