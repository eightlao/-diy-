namespace HextechRunesrzdiy180;

/// <summary>每当你获得易伤时，将同等层数的易伤给予所有敌人，并获得100层残酷</summary>
public sealed partial class RzdiyHex137Rune : RzdiyHexBatchRune
{
	private const decimal CrueltyAmount = 100m;

	protected override bool IsRoleAllowed(Player player) => IsIroncladPlayer(player);

	public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
	{
		if (Owner.Creature.IsDead
			|| amount <= 0m
			|| power is not VulnerablePower
			|| power.Owner != Owner.Creature)
		{
			return;
		}

		HextechCombatState? combatState = Owner.Creature.CombatState;
		if (combatState == null)
		{
			return;
		}

		Flash();
		foreach (Creature enemy in combatState.Enemies.Where(static enemy => !enemy.IsDead).ToList())
		{
			await PowerCmd.Apply<VulnerablePower>(choiceContext, enemy, amount, Owner.Creature, null);
		}

		await PowerCmd.Apply<CrueltyPower>(choiceContext, Owner.Creature, CrueltyAmount, Owner.Creature, null);
	}
}
