namespace HextechRunesrzdiy180;

// ============================================================================
// 048 谁选的硫磺！（联机敌方，金色；isAvailable 只允许联机局）
// 2026-12-23 round146：E80 改为「回合开始，我方所有成员获得两点力量，每有一个友方因此获得力量，所有敌人便获得0/1/1点力量」。
// 玩家回合开始时：所有存活玩家获得 2 点力量；统计实际因此获得力量的友方数 n，
// 再给所有敌人 n × (0/1/1) 点力量。
// amountAct1/2/3 编码为 1/2/2：Amount-1 才是额外值 0/1/1（层数 0 的档位无法施加 Power）。
// ============================================================================

public sealed class RzdiyHex048EnemyPower : PowerModel
{
	private const decimal BaseStrengthGain = 2m;

	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override bool IsVisibleInternal => false;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => Array.Empty<IHoverTip>(); // 文本严格对齐 H：不显示额外悬浮提示

	public override async Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		if (side != CombatSide.Player
			|| Owner.IsDead
			|| !RzdiyEnemyHexShared.IsLeadInstance<RzdiyHex048EnemyPower>(this))
		{
			return;
		}

		// 2026-12-23 round155：“我方所有成员”包含所有玩家侧生物（含奥斯提等宠物/召唤物），不能只遍历 Players。
		List<Creature> allies = combatState.Allies
			.Where(static ally => ally != null && ally.IsAlive)
			.OrderBy(static ally => ally.IsPlayer ? ally.Player.NetId : 0UL)
			.ThenBy(static ally => ally.CombatId ?? uint.MaxValue)
			.ToList();
		if (allies.Count == 0)
		{
			return;
		}

		int strengthened = 0;
		foreach (Creature ally in allies)
		{
			try
			{
				int before = ally.GetPowerAmount<StrengthPower>();
				await PowerCmd.Apply<StrengthPower>(choiceContext, ally, BaseStrengthGain, Owner, null);
				if (ally.GetPowerAmount<StrengthPower>() > before)
				{
					strengthened++;
				}
			}
			catch (Exception ex)
			{
				PackLog.Warn("RzdiyHex048", $"all-ally Strength apply failed: target={ally.CombatId} error={ex.GetType().Name}: {ex.Message}");
			}
		}

		int extraPerAlly = Math.Max(0, Amount - 1);
		if (strengthened <= 0 || extraPerAlly <= 0)
		{
			return;
		}

		List<Creature> enemies = combatState.Enemies.Where(static enemy => enemy.IsAlive).ToList();
		if (enemies.Count == 0)
		{
			return;
		}

		decimal extra = (decimal)extraPerAlly * strengthened;
		Flash();
		foreach (Creature enemy in enemies)
		{
			await PowerCmd.Apply<StrengthPower>(choiceContext, enemy, extra, Owner, null);
		}
	}
}
