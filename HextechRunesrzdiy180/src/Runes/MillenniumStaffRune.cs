namespace HextechRunesrzdiy180;

/// <summary>
/// 千年锡杖（通用，白银）：战斗开始时，使所有敌人晕眩 1 回合。
/// 0.115.0 没有「晕眩」层数类 power：原版以 CreatureCmd.Stun 把敌人的下一个招式替换为 STUNNED
/// （该敌人下一回合无法行动，之后回到它原先的招式），这里按原版机制对每个可攻击敌人调用一次。
/// </summary>
public sealed class MillenniumStaffRune : HextechRelicBase
{
	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DynamicVar("Turns", 1m)
	];


	public override bool IsAvailableForPlayer(Player player)
	{
		return true;
	}

	public override async Task BeforeCombatStart()
	{
		if (Owner.Creature.IsDead || Owner.Creature.CombatState == null)
		{
			return;
		}

		List<Creature> enemies = Owner.Creature.CombatState.HittableEnemies
			.Where(static enemy => enemy.IsAlive)
			.ToList();
		if (enemies.Count == 0)
		{
			return;
		}

		Flash(enemies);
		foreach (Creature enemy in enemies)
		{
			await CreatureCmd.Stun(enemy);
		}
	}
}
