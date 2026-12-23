namespace HextechRunesrzdiy180;

/// <summary>敌方「撵轧」：所有敌人获得 50 层残酷。原版易伤会读取攻击者的残酷，不需要额外处理伤害。</summary>
public sealed class RzdiyHex128EnemyPower : EnemyHexPower
{
	public override PowerType Type => PowerType.Buff;

	// 每个敌人入场时各得到一份本能力，中途出现的敌人因此也会补上残酷。
	public override async Task AfterApplied(Creature? applier, CardModel? cardSource)
	{
		if (Owner.CombatState is not { } combatState)
		{
			return;
		}

		PlayerChoiceContext choiceContext = new ThrowingPlayerChoiceContext();
		foreach (Creature enemy in combatState.Enemies
			.Where(static enemy => enemy.IsAlive && enemy.GetPower<CrueltyPower>() == null)
			.ToList())
		{
			await PowerCmd.Apply<CrueltyPower>(choiceContext, enemy, Amount, Owner, null);
		}
	}
}
