namespace HextechRunesrzdiy220;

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

	/// <summary>
	/// 多人联机：敌方护盾类海克斯的数值/阈值按玩家人数放大——2 人 2 倍、3 人 3 倍（每多一名玩家加一倍）。
	/// 原版 PowerModel.ShouldScaleInMultiplayer 默认 false，这里对用 Amount 结算的护盾效果显式乘人数。
	/// </summary>
	internal static decimal ScaleShieldByPlayerCount(ICombatState combatState, decimal value)
	{
		return value * Math.Max(1, combatState.Players.Count);
	}

	/// <summary>按当前阶段/幕取强度；阶段索引与幕不一致时与本体同口径补足（第三幕之后沿用第三幕）。</summary>
	internal static int TierValue(IRunState runState, int act1, int act2, int act3)
	{
		return EnemyHexStageTier.ResolveCurrentTier(runState) switch
		{
			<= 1 => act1,
			2 => act2,
			_ => act3
		};
	}
}
