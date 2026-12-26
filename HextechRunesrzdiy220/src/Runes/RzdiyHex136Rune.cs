namespace HextechRunesrzdiy220;

/// <summary>「凶煞」（战士）：你带有易伤时，受到的伤害减少 40%。</summary>
public sealed class RzdiyHex136Rune : PackHexRune
{
	private const decimal VulnerableDamageMultiplier = 0.6m;

	public override decimal ModifyDamageMultiplicativeCompat(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		return amount > 0m && target == Owner.Creature && target.GetPowerAmount<VulnerablePower>() > 0 ? VulnerableDamageMultiplier : 1m;
	}
}
