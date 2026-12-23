namespace HextechRunesrzdiy180;

// 核心充能（060）的临时力量/敏捷：继承原版临时 Power 基类，OriginModel 指向 060 符文，以获得正确标题/悬浮提示/回合末回收。
public sealed class RzdiyHex060TemporaryStrengthPower : TemporaryStrengthPower
{
	public override AbstractModel OriginModel => ModelDb.Relic<RzdiyHex060Rune>();
}

public sealed class RzdiyHex060TemporaryDexterityPower : TemporaryDexterityPower
{
	public override AbstractModel OriginModel => ModelDb.Relic<RzdiyHex060Rune>();
}
