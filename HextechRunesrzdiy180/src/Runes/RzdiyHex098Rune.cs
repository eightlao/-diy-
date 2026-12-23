namespace HextechRunesrzdiy180;

/// <summary>「死期将至」（猎人）：你给予的中毒改为三倍层数的灾厄。</summary>
/// <remarks>转换方式与 <see cref="RzdiyHex097Rune"/> 相同。</remarks>
public sealed class RzdiyHex098Rune : PackHexRune
{
	private const decimal DoomPerPoison = 3m;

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
		if (RzdiyHex097Rune.Converting.IsActive
			|| Owner.Creature.IsDead
			|| canonicalPower is not PoisonPower
			|| amount <= 0m
			|| target.Side != CombatSide.Enemy
			|| target.IsDead
			|| applier != Owner.Creature)
		{
			return false;
		}

		_pending.Enqueue((target, amount));
		modifiedAmount = 0m;
		return true;
	}

	public override async Task AfterModifyingPowerAmountReceived(PowerModel power)
	{
		if (power is not PoisonPower || !_pending.TryDequeue(out (Creature Target, decimal Poison) pending) || pending.Target.IsDead)
		{
			return;
		}

		Flash([pending.Target]);
		await RzdiyHex097Rune.Converting.RunAsync(() => PowerCmd.Apply<DoomPower>(null, pending.Target, pending.Poison * DoomPerPoison, Owner.Creature, null));
	}
}
