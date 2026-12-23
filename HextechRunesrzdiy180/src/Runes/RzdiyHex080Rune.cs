namespace HextechRunesrzdiy180;

/// <summary>你不会再被施加虚弱和易伤</summary>
public sealed partial class RzdiyHex080Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override bool TryModifyPowerAmountReceived(PowerModel canonicalPower, Creature target, decimal amount, Creature? applier, out decimal modifiedAmount)
	{
		modifiedAmount = amount;
		if (target != Owner.Creature
			|| amount <= 0m
			|| (canonicalPower is not WeakPower && canonicalPower is not VulnerablePower))
		{
			return false;
		}

		modifiedAmount = 0m;
		return true;
	}

	public override Task AfterModifyingPowerAmountReceived(PowerModel power)
	{
		if (power is WeakPower or VulnerablePower)
		{
			Flash([Owner.Creature]);
		}

		return Task.CompletedTask;
	}
}
