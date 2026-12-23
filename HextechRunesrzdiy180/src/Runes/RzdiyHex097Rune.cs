namespace HextechRunesrzdiy180;

/// <summary>你的灾厄变为一半中毒</summary>
public sealed partial class RzdiyHex097Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => IsNecrobinderPlayer(player);

	private readonly Queue<(Creature Target, decimal Poison)> _pendingDoomConversions = new();

	public override Task BeforeCombatStart()
	{
		_pendingDoomConversions.Clear();
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_pendingDoomConversions.Clear();
		return Task.CompletedTask;
	}

	// 「你的灾厄」= 由你（持有者）施加的 DoomPower。把它按 50% 改为中毒：TryModify 里把本次 Doom 数值压成 0，
	// 再在 AfterModifyingPowerAmountReceived 里给同一目标补 PoisonPower。
	public override bool TryModifyPowerAmountReceived(PowerModel canonicalPower, Creature target, decimal amount, Creature? applier, out decimal modifiedAmount)
	{
		modifiedAmount = amount;
		if (RzdiyHex097098Compatibility.IsConverting)
		{
			return false;
		}
		if (canonicalPower is not DoomPower
			|| amount <= 0m
			|| target.Side != CombatSide.Enemy
			|| applier != Owner.Creature)
		{
			return false;
		}

		_pendingDoomConversions.Enqueue((target, Math.Floor(amount / 2m)));
		modifiedAmount = 0m;
		return true;
	}

	public override async Task AfterModifyingPowerAmountReceived(PowerModel power)
	{
		if (power is not DoomPower || _pendingDoomConversions.Count == 0)
		{
			return;
		}

		(Creature target, decimal poison) = _pendingDoomConversions.Dequeue();
		if (poison <= 0m || target.IsDead)
		{
			return;
		}

		Flash([target]);
		using (RzdiyHex097098Compatibility.BeginConversion())
		{
			await PowerCmd.Apply<PoisonPower>(new BlockingPlayerChoiceContext(), target, poison, Owner.Creature, null);
		}
	}
}
