namespace HextechRunesrzdiy180;

/// <summary>敌方海克斯能力共用的判定。</summary>
internal static class EnemyHexRules
{
	/// <summary>
	/// 同一个敌方海克斯会给每个敌人各一份能力。改玩家或全场的效果只由存活持有者中 CombatId 最小的一份执行，
	/// 避免按敌人数量重复结算；各端的 CombatId 一致，因此选出的是同一份。
	/// </summary>
	internal static bool IsLeadInstance<TPower>(TPower self) where TPower : PowerModel
	{
		if (self.Owner.CombatState is not { } combatState)
		{
			return false;
		}

		uint selfId = self.Owner.CombatId ?? uint.MaxValue;
		return !combatState.Enemies.Any(enemy => enemy.IsAlive
			&& enemy.GetPower<TPower>() != null
			&& (enemy.CombatId ?? uint.MaxValue) < selfId);
	}

	internal static IEnumerable<Player> GetAlivePlayers(ICombatState combatState)
	{
		return combatState.Players.Where(static player => !player.Creature.IsDead);
	}

	/// <summary>按当前幕取强度；第三幕之后沿用第三幕。</summary>
	internal static int TierValue(IRunState runState, int act1, int act2, int act3)
	{
		return runState.CurrentActIndex switch
		{
			<= 0 => act1,
			1 => act2,
			_ => act3
		};
	}
}
