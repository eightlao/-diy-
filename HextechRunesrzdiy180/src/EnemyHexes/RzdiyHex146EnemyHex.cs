using System.Runtime.CompilerServices;

namespace HextechRunesrzdiy180;

// ============================================================================
// 146 能量汲取（敌方，金色）
// 原文：每当敌方造成未被格挡的伤害时，下回合你的能量-1，每回合至多触发两次。
// AfterDamageGiven：该敌人（dealer == Owner）造成 result.UnblockedDamage > 0 的伤害且目标是玩家时，
// 给该玩家施加 1 层 RzdiyHex146EnergyDrainPower（下回合能量重置后 -1，触发后移除自身）。
// 「每回合至多触发两次」按本场战斗的 RoundNumber 记共享账（全场所有敌人共计数）；Amount=2（2/2/2）。
// ============================================================================

public sealed class RzdiyHex146EnemyPower : PowerModel
{
	private sealed class RoundProcState
	{
		internal int Round = -1;
		internal int Count;
	}

	private static readonly ConditionalWeakTable<ICombatState, RoundProcState> RoundProcs = new();

	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override bool IsVisibleInternal => false;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => Array.Empty<IHoverTip>(); // 文本严格对齐 H：不显示额外悬浮提示

	public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
	{
		if (dealer != Owner
			|| result.UnblockedDamage <= 0
			|| target == null
			|| target.Side != CombatSide.Player
			|| target.Player == null)
		{
			return;
		}

		ICombatState? combatState = Owner.CombatState;
		if (combatState == null)
		{
			return;
		}

		RoundProcState state = RoundProcs.GetOrCreateValue(combatState);
		if (state.Round != combatState.RoundNumber)
		{
			state.Round = combatState.RoundNumber;
			state.Count = 0;
		}

		int maxTriggers = Math.Max(1, Amount);
		if (state.Count >= maxTriggers)
		{
			return;
		}

		state.Count++;
		Flash();
		await PowerCmd.Apply<RzdiyHex146EnergyDrainPower>(choiceContext, target, 1m, Owner, null);
	}
}

/// <summary>146 施加给玩家的「下回合能量 -1」：下个玩家回合能量重置后扣除 Amount 点并移除自身。</summary>
public sealed class RzdiyHex146EnergyDrainPower : PowerModel
{
	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override bool IsVisibleInternal => false;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => Array.Empty<IHoverTip>(); // 文本严格对齐 H：不显示额外悬浮提示

	public override async Task AfterEnergyReset(Player player)
	{
		if (player != Owner.Player || Amount <= 0)
		{
			return;
		}

		int amount = Amount;
		await PlayerCmd.LoseEnergy(amount, player);
		await PowerCmd.Remove(this);
	}
}
