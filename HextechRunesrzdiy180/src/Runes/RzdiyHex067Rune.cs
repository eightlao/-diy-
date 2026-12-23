namespace HextechRunesrzdiy180;

/// <summary>每当你失去生命值时，抽一张牌</summary>
public sealed partial class RzdiyHex067Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => IsIroncladPlayer(player);

	public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
	{
		if (creature != Owner.Creature
			|| delta >= 0m
			|| Owner.Creature.IsDead
			|| Owner.PlayerCombatState == null
			|| Owner.Creature.CombatState == null
			|| !CombatManager.Instance.IsInProgress
			|| CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}

		Flash();
		await CardPileCmd.Draw(new BlockingPlayerChoiceContext(), 1m, Owner, fromHandDraw: false);
	}
}
