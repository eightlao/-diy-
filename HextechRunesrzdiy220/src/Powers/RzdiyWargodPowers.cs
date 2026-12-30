namespace HextechRunesrzdiy220;

/// <summary>「五重战神」的「残暴」（StS1 Brutality）：每层在回合开始时失去 1 点生命并抽 1 张牌；重复获得可叠加。</summary>
public sealed class RzdiyBrutalityPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player.Creature != Owner || Owner.IsDead)
		{
			return;
		}

		int stacks = RzdiyWargodRules.Stacks(Amount);
		await CreatureCmd.Damage(choiceContext, Owner, stacks, ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, null, null);
		// 残暴可能把自己扣死；死亡后不再抽牌（避免对已死亡玩家执行抽牌流程）。
		if (Owner.IsAlive && player.Creature.IsAlive)
		{
			await CardPileCmd.Draw(choiceContext, stacks, player);
		}
	}
}

/// <summary>「五重战神」的「研习」（StS1 Study）：每层在回合结束时将 1 张洞察加入抽牌堆；重复获得可叠加。</summary>
public sealed class RzdiyStudyPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side != CombatSide.Player
			|| Owner.IsDead
			|| !participants.Contains(Owner)
			|| Owner.Player is not { } player
			|| Owner.CombatState is not { } combatState)
		{
			return;
		}

		int insights = RzdiyWargodRules.Stacks(Amount);
		for (int i = 0; i < insights; i++)
		{
			CardModel insight = combatState.CreateCard<RzdiyInsightCard>(player);
			await CardPileCmd.Add(insight, PileType.Draw);
		}
	}
}

/// <summary>五重战神能力的纯规则：层数至少按 1 层结算；重复获得同一效果时按层数叠加。</summary>
internal static class RzdiyWargodRules
{
	/// <summary>五重战神能力施加动画（NPowerAppliedVfx 约 1.25 秒）播放完后再进入首回合结算的额外等待：快速 / 标准模式。</summary>
	internal const float AnimationSettleFastSeconds = 0.8f;
	internal const float AnimationSettleStandardSeconds = 1.6f;

	internal static int Stacks(int amount)
	{
		return Math.Max(1, amount);
	}

	/// <summary>至少成功施加一项能力时才等待；全部失败则不需要为动画额外等待。</summary>
	internal static bool ShouldWaitForAnimation(bool anyPowerApplied)
	{
		return anyPowerApplied;
	}
}
