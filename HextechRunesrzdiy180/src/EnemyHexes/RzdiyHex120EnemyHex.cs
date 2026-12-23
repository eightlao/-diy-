namespace HextechRunesrzdiy180;

// ============================================================================
// 120 孤注一掷（敌方，金色）— 2026-12-21 新效果：效果与孤注一掷都给予敌方（不再给玩家加牌）。
// 敌方回合开始时（AfterSideTurnStart，旧格挡已清空），所有存活敌人获得 25/45/120 格挡，并各获得 TheGambitPower。
// TheGambitPower 原版对任意 owner 生效（AfterDamageReceived 只看 target == Owner），不需要另写对称逻辑。
// 旧实现（AfterPlayerTurnStart 给玩家格挡 + AfterRoomEntered 给玩家牌组加 TheGambit 牌）已移除。
// ============================================================================

public sealed class RzdiyHex120EnemyPower : PowerModel
{
	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override bool IsVisibleInternal => false;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => Array.Empty<IHoverTip>(); // 文本严格对齐 H：不显示额外悬浮提示

	public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		if (side != CombatSide.Enemy
			|| Owner.IsDead
			|| !RzdiyEnemyHexShared.IsLeadInstance<RzdiyHex120EnemyPower>(this))
		{
			return;
		}

		List<Creature> enemies = combatState.Enemies.Where(static enemy => enemy.IsAlive).ToList();
		if (enemies.Count == 0)
		{
			return;
		}

		PlayerChoiceContext choiceContext = new ThrowingPlayerChoiceContext();
		Flash();
		foreach (Creature enemy in enemies)
		{
			await CreatureCmd.GainBlock(enemy, Amount, ValueProp.Unpowered, null);
			if (enemy.GetPower<TheGambitPower>() == null)
			{
				await PowerCmd.Apply<TheGambitPower>(choiceContext, enemy, 1m, Owner, null);
			}
		}
	}
}
