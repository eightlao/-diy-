namespace HextechRunesrzdiy180;

/// <summary>「生姜与芜菁」（通用）：你不会再被施加虚弱和易伤。</summary>
public sealed class RzdiyHex080Rune : PackHexRune
{
	public override bool TryModifyPowerAmountReceived(PowerModel canonicalPower, Creature target, decimal amount, Creature? applier, out decimal modifiedAmount)
	{
		bool blocked = target == Owner.Creature && amount > 0m && canonicalPower is WeakPower or VulnerablePower;
		modifiedAmount = blocked ? 0m : amount;
		return blocked;
	}

	public override Task AfterModifyingPowerAmountReceived(PowerModel power)
	{
		Flash([Owner.Creature]);
		return Task.CompletedTask;
	}
}
