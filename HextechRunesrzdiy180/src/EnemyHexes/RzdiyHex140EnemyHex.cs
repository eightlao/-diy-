namespace HextechRunesrzdiy180;

// ============================================================================
// 140 强力护盾（敌方，棱彩）
// 原文：回合结束时，若你的护甲大于等于16，将其修改至15点。
// 玩家侧回合结束后（AfterSideTurnEnd，和 RzdiyHex139Rune 同钩子位置）：
// 每名护甲 >= 16 的存活玩家护甲直接改到 15（LoseBlockInternal，和 139 的 GainBlockInternal 对称）。
// round147：加 IsLeadInstance 守卫（多敌人各带一份 140 时只让存活最小 CombatId 执行一次）；另 139 在同场时让位给 140。
// ============================================================================

public sealed class RzdiyHex140EnemyPower : PowerModel
{
	private const int Threshold = 16;
	private const int ClampedBlock = 15;

	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override bool IsVisibleInternal => false;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => Array.Empty<IHoverTip>(); // 文本严格对齐 H：不显示额外悬浮提示

	public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side != CombatSide.Player || Owner.IsDead || !RzdiyEnemyHexShared.IsLeadInstance<RzdiyHex140EnemyPower>(this))
		{
			return Task.CompletedTask;
		}

		ICombatState? combatState = Owner.CombatState;
		if (combatState == null)
		{
			return Task.CompletedTask;
		}

		foreach (Player player in RzdiyEnemyHexShared.GetAlivePlayers(combatState))
		{
			Creature creature = player.Creature;
			int block = creature.Block;
			if (block < Threshold)
			{
				continue;
			}

			creature.LoseBlockInternal(block - ClampedBlock);
		}

		return Task.CompletedTask;
	}
}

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
