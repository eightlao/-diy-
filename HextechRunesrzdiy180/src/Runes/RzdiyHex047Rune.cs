namespace HextechRunesrzdiy180;

/// <summary>回合开始，所有敌人获得一点力量，每有一个敌人因此获得力量，我方所有成员便获得两点力量</summary>
public sealed partial class RzdiyHex047Rune : RzdiyHexBatchRune
{
	private const decimal EnemyStrengthGain = 1m;
	private const decimal AllyStrengthPerEnemy = 2m;


	protected override bool IsRoleAllowed(Player player) => IsNetworkMultiplayer();

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner
			|| Owner.Creature.IsDead
			|| Owner.Creature.CombatState is not HextechCombatState combatState
			|| CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}

		List<Creature> enemies = combatState.Enemies.Where(static enemy => enemy.IsAlive).ToList();
		if (enemies.Count == 0)
		{
			return;
		}

		int strengthened = 0;
		foreach (Creature enemy in enemies)
		{
			int before = enemy.GetPowerAmount<StrengthPower>();
			await PowerCmd.Apply<StrengthPower>(choiceContext, enemy, EnemyStrengthGain, Owner.Creature, null);
			if (enemy.GetPowerAmount<StrengthPower>() > before)
			{
				strengthened++;
			}
		}

		if (strengthened <= 0)
		{
			return;
		}

		decimal allyAmount = AllyStrengthPerEnemy * strengthened;
		// 2026-12-23 round155：“我方所有成员”包含所有玩家侧生物（含奥斯提等宠物/召唤物），不能只遍历 Players。
		List<Creature> allies = combatState.Allies
			.Where(static ally => ally != null && ally.IsAlive)
			.OrderBy(static ally => ally.IsPlayer ? ally.Player.NetId : 0UL)
			.ThenBy(static ally => ally.CombatId ?? uint.MaxValue)
			.ToList();
		Flash(allies);
		foreach (Creature ally in allies)
		{
			try
			{
				await PowerCmd.Apply<StrengthPower>(choiceContext, ally, allyAmount, Owner.Creature, null);
			}
			catch (Exception ex)
			{
				PackLog.Warn("RzdiyHex047", $"all-ally Strength apply failed: source={Owner.NetId} target={ally.CombatId} amount={allyAmount} error={ex.GetType().Name}: {ex.Message}");
			}
		}
	}
}
