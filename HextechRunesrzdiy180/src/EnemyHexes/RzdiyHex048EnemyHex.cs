namespace HextechRunesrzdiy180;

/// <summary>敌方「谁选的硫磺！」（仅联机）：玩家回合开始时，我方所有成员获得 2 点力量；每有一名友方因此获得力量，所有敌人获得 0/1/1 点力量。</summary>
public sealed class RzdiyHex048EnemyPower : EnemyHexPower
{
	private const decimal AllyStrength = 2m;

	// 登记 0 层不会施加能力，所以登记值比实际值大 1。
	private int EnemyStrengthPerAlly => Math.Max(0, Amount - 1);

	public override async Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		if (side != CombatSide.Player || Owner.IsDead || !EnemyHexRules.IsLeadInstance(this))
		{
			return;
		}

		// 某个玩家的额外回合只有该玩家参与，其余友方不算回合开始。participants 不含宠物，按主人判断。
		List<Creature> allies = combatState.Allies
			.Where(ally => ally.IsAlive && participants.Contains(ally.PetOwner?.Creature ?? ally))
			.OrderBy(static ally => ally.Player?.NetId ?? 0UL)
			.ThenBy(static ally => ally.CombatId ?? uint.MaxValue)
			.ToList();
		int strengthened = 0;
		foreach (Creature ally in allies)
		{
			int before = ally.GetPowerAmount<StrengthPower>();
			await PowerCmd.Apply<StrengthPower>(choiceContext, ally, AllyStrength, Owner, null);
			if (ally.GetPowerAmount<StrengthPower>() > before)
			{
				strengthened++;
			}
		}

		decimal enemyStrength = EnemyStrengthPerAlly * strengthened;
		if (enemyStrength <= 0m)
		{
			return;
		}

		Flash();
		foreach (Creature enemy in combatState.Enemies.Where(static enemy => enemy.IsAlive).ToList())
		{
			await PowerCmd.Apply<StrengthPower>(choiceContext, enemy, enemyStrength, Owner, null);
		}
	}
}
