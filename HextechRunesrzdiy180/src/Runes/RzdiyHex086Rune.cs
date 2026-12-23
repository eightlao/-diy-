namespace HextechRunesrzdiy180;

/// <summary>回合开始时，获得两层覆甲并失去一点力量</summary>
public sealed partial class RzdiyHex086Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => IsNecrobinderPlayer(player);

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner || Owner.Creature.IsDead || Owner.Creature.CombatState == null)
		{
			return;
		}

		Flash();
		await PowerCmd.Apply<PlatingPower>(choiceContext, Owner.Creature, 2m, Owner.Creature, null);
		await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, -1m, Owner.Creature, null);
	}
}
