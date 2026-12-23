namespace HextechRunesrzdiy180;

/// <summary>「谁选的硫磺！」（通用，联机）：自己的回合开始时，所有敌人获得 1 点力量；每有一个敌人因此获得力量，我方所有成员（包括奥斯提等宠物）获得 2 点力量。</summary>
public sealed class RzdiyHex047Rune : PackHexRune, IMultiplayerOnlyHex
{
	private const decimal EnemyStrength = 1m;
	private const decimal AllyStrengthPerEnemy = 2m;

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner
			|| Owner.Creature.IsDead
			|| Owner.Creature.CombatState is not { } combatState
			|| CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}

		// 其他效果可能挡掉这点力量，所以按给予前后的层数统计。
		int strengthenedEnemies = 0;
		foreach (Creature enemy in combatState.Enemies.Where(static enemy => enemy.IsAlive).ToList())
		{
			int before = enemy.GetPowerAmount<StrengthPower>();
			await PowerCmd.Apply<StrengthPower>(choiceContext, enemy, EnemyStrength, Owner.Creature, null);
			if (enemy.GetPowerAmount<StrengthPower>() > before)
			{
				strengthenedEnemies++;
			}
		}

		if (strengthenedEnemies == 0)
		{
			return;
		}

		List<Creature> allies = combatState.Allies
			.Where(static ally => ally.IsAlive)
			.OrderBy(static ally => ally.Player?.NetId ?? 0UL)
			.ThenBy(static ally => ally.CombatId ?? uint.MaxValue)
			.ToList();
		Flash(allies);
		foreach (Creature ally in allies)
		{
			await PowerCmd.Apply<StrengthPower>(choiceContext, ally, AllyStrengthPerEnemy * strengthenedEnemies, Owner.Creature, null);
		}
	}
}
