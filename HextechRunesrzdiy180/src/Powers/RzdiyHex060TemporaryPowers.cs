namespace HextechRunesrzdiy180;

// 「核心充能」给予的临时力量和临时敏捷。

public sealed class RzdiyHex060TemporaryStrengthPower : TemporaryStrengthPower
{
	public override AbstractModel OriginModel => ModelDb.Relic<RzdiyHex060Rune>();
}

public sealed class RzdiyHex060TemporaryDexterityPower : TemporaryDexterityPower
{
	public override AbstractModel OriginModel => ModelDb.Relic<RzdiyHex060Rune>();
}
