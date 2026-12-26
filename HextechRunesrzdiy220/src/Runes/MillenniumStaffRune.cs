namespace HextechRunesrzdiy220;

/// <summary>「千年锡杖」（通用）：战斗开始时，击晕所有敌人。</summary>
public sealed class MillenniumStaffRune : PackHexRune
{
	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DynamicVar("Turns", 1m)
	];

	public override async Task BeforeCombatStart()
	{
		if (Owner.Creature.IsDead || Owner.Creature.CombatState is not { } combatState)
		{
			return;
		}

		List<Creature> enemies = combatState.HittableEnemies.ToList();
		if (enemies.Count == 0)
		{
			return;
		}

		Flash(enemies);
		foreach (Creature enemy in enemies.Where(static enemy => enemy.IsAlive))
		{
			await CreatureCmd.Stun(enemy);
		}
	}
}
