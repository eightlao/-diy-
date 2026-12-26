namespace HextechRunesrzdiy220;

/// <summary>「鬼神」（战士）：你获得易伤时，给予所有敌人等量易伤，并获得 100 层残酷。</summary>
public sealed class RzdiyHex137Rune : PackHexRune
{
	private const decimal CrueltyAmount = 100m;

	public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
	{
		if (Owner.Creature.IsDead
			|| amount <= 0m
			|| power is not VulnerablePower
			|| power.Owner != Owner.Creature
			|| Owner.Creature.CombatState is not { } combatState)
		{
			return;
		}

		Flash();
		List<Creature> enemies = combatState.Enemies.Where(static enemy => enemy.IsAlive).ToList();
		foreach (Creature enemy in enemies.Where(static enemy => enemy.IsAlive))
		{
			await PowerCmd.Apply<VulnerablePower>(choiceContext, enemy, amount, Owner.Creature, null);
		}

		await PowerCmd.Apply<CrueltyPower>(choiceContext, Owner.Creature, CrueltyAmount, Owner.Creature, null);
	}
}
