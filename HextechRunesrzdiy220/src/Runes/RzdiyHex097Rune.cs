namespace HextechRunesrzdiy220;

/// <summary>「生不如死」（亡灵契约师）：你给予的灾厄改为一半层数的中毒。</summary>
/// <remarks>
/// 在数值被接收之前改成 0，再由原版成对调用的 <see cref="AfterModifyingPowerAmountReceived"/> 补上转换后的能力，
/// 目标自始至终不会得到原来的能力。与「死期将至」方向相反，同时持有时每次给予只转换一次。
/// </remarks>
public sealed class RzdiyHex097Rune : PackHexRune
{
	/// <summary>正在补上转换后的能力；此期间「生不如死」和「死期将至」都不再转换，避免来回循环。</summary>
	internal static readonly HextechScopedDepthGuard Converting = new();

	// 每次克隆都换新队列，否则多名持有者会共用同一份。
	private Queue<(Creature Target, decimal Poison)> _pending = new();

	protected override void AfterCloned()
	{
		base.AfterCloned();
		_pending = new();
	}

	public override Task BeforeCombatStart()
	{
		_pending.Clear();
		return Task.CompletedTask;
	}

	public override bool TryModifyPowerAmountReceived(PowerModel canonicalPower, Creature target, decimal amount, Creature? applier, out decimal modifiedAmount)
	{
		modifiedAmount = amount;
		if (Converting.IsActive
			|| canonicalPower is not DoomPower
			|| amount <= 0m
			|| target.Side != CombatSide.Enemy
			|| applier != Owner.Creature)
		{
			return false;
		}

		_pending.Enqueue((target, Math.Floor(amount / 2m)));
		modifiedAmount = 0m;
		return true;
	}

	public override async Task AfterModifyingPowerAmountReceived(PowerModel power)
	{
		if (power is not DoomPower || !_pending.TryDequeue(out (Creature Target, decimal Poison) pending))
		{
			return;
		}

		if (pending.Poison > 0m && !pending.Target.IsDead)
		{
			Flash([pending.Target]);
			await Converting.RunAsync(() => PowerCmd.Apply<PoisonPower>(new BlockingPlayerChoiceContext(), pending.Target, pending.Poison, Owner.Creature, null));
		}
	}
}
