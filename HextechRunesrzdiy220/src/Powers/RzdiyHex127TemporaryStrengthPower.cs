namespace HextechRunesrzdiy220;

/// <summary>「撵轧」造成的临时失去力量。</summary>
public sealed class RzdiyHex127TemporaryStrengthPower : TemporaryStrengthPower
{
	public override AbstractModel OriginModel => ModelDb.Relic<RzdiyHex127Rune>();

	protected override bool IsPositive => false;
}
