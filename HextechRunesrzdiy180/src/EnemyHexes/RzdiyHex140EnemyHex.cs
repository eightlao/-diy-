namespace HextechRunesrzdiy180;

/// <summary>敌方「强力护盾」：玩家回合结束时，格挡不低于 16 点的玩家改为 15 点。</summary>
public sealed class RzdiyHex140EnemyPower : EnemyHexPower
{
	private const int Threshold = 16;
	private const int ReducedBlock = 15;

	/// <summary>
	/// 场上是否有存活敌人带着本能力。玩家的「强力护盾」会把格挡补到 16 点，两者同时存在时只结算敌方这一条，
	/// 结果不依赖监听顺序。
	/// </summary>
	internal static bool IsPresent(ICombatState? combatState)
	{
		return combatState?.Enemies.Any(static enemy => enemy.IsAlive && enemy.GetPower<RzdiyHex140EnemyPower>() != null) == true;
	}

	public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side != CombatSide.Player
			|| Owner.IsDead
			|| Owner.CombatState is not { } combatState
			|| !EnemyHexRules.IsLeadInstance(this))
		{
			return Task.CompletedTask;
		}

		foreach (Player player in EnemyHexRules.GetAlivePlayers(combatState))
		{
			Creature creature = player.Creature;
			if (participants.Contains(creature) && creature.Block >= Threshold)
			{
				creature.LoseBlockInternal(creature.Block - ReducedBlock);
			}
		}

		return Task.CompletedTask;
	}
}
