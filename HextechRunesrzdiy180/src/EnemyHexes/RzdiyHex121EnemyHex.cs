namespace HextechRunesrzdiy180;

// ============================================================================
// 121 自动防御（敌方，银色）
// 原文：回合结束时，如果没有格挡，则获得5/10/15点格挡。
// 玩家侧回合结束前（BeforeSideTurnEnd，和 RzdiyHex110Rune 同节奏）：每个没有格挡的存活玩家
// 获得 5/10/15 点格挡（该格挡可挡住接下来的敌人回合）。
// ============================================================================

public sealed class RzdiyHex121EnemyPower : PowerModel
{
	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override bool IsVisibleInternal => false;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => Array.Empty<IHoverTip>(); // 文本严格对齐 H：不显示额外悬浮提示

	public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side != CombatSide.Player
			|| Owner.IsDead
			|| !RzdiyEnemyHexShared.IsLeadInstance<RzdiyHex121EnemyPower>(this))
		{
			return;
		}

		ICombatState? combatState = Owner.CombatState;
		if (combatState == null)
		{
			return;
		}

		foreach (Player player in RzdiyEnemyHexShared.GetAlivePlayers(combatState))
		{
			Creature creature = player.Creature;
			if (creature.Block > 0)
			{
				continue;
			}

			await CreatureCmd.GainBlock(creature, Amount, ValueProp.Unpowered, null);
		}
	}
}
