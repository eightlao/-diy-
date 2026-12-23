namespace HextechRunes;

/// <summary>
/// round147：我方 139「强力护盾」（不足16→16）与敌方 140「强力护盾」（≥16→15）同时生效时的兼容仲裁。
///
/// 两者都挂 AfterSideTurnEnd，且会互相把 Block 改回对方的方向；按原顺序 139 先把 Block 补齐到16，
/// 随后 140 压回15，同一回合产生两次矛盾改写，且结果依赖监听器顺序。这里显式规定：
/// 有存活敌人带着 140 时，139 不再先补16，固定由 140 结算（≥16→15）。
/// </summary>
internal static class RzdiyHexShieldCompat
{
	/// <summary>是否有存活敌人正在携带敌方 140「强力护盾」Power。</summary>
	internal static bool EnemyShield140Active(ICombatState? combatState)
	{
		if (combatState == null)
		{
			return false;
		}

		foreach (Creature enemy in combatState.Enemies)
		{
			if (enemy.IsAlive && enemy.GetPower<RzdiyHex140EnemyPower>() != null)
			{
				return true;
			}
		}

		return false;
	}
}
