namespace HextechRunesrzdiy180;

/// <summary>
/// 撵轧（RzdiyHex127Rune）专用“本回合失去力量”包装：OriginModel 指向该海克斯，
/// 使临时力量层的悬停来源显示为「撵轧」而不是借用的药水/牌；机制与原版 TemporaryStrengthPower 完全一致。
/// </summary>
public sealed class RzdiyHex127TemporaryStrengthPower : TemporaryStrengthPower
{
	public override AbstractModel OriginModel => ModelDb.Relic<RzdiyHex127Rune>();

	protected override bool IsPositive => false;
}
