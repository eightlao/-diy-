namespace HextechRunesrzdiy180;

/// <summary>当你持有易伤时，获得的40%伤害减免</summary>
public sealed partial class RzdiyHex136Rune : RzdiyHexBatchRune
{
	private const decimal VulnerableDamageMultiplier = 0.6m;

	protected override bool IsRoleAllowed(Player player) => IsIroncladPlayer(player);

	public override decimal ModifyDamageMultiplicativeCompat(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		if (amount <= 0m || target != Owner.Creature)
		{
			return 1m;
		}

		return Owner.Creature.GetPowerAmount<VulnerablePower>() > 0 ? VulnerableDamageMultiplier : 1m;
	}
}
