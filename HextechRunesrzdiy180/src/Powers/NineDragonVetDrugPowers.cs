namespace HextechRunesrzdiy180;

// 真.九龙之力四张临时力量牌专用 Power（OriginModel 指向各自卡片；不共享 HextechTemporary*，否则悬停显示主宰）。
public sealed class MetenoloneTemporaryStrengthPower : TemporaryStrengthPower
{
	public override AbstractModel OriginModel => ModelDb.Card<MetenoloneCard>();
}

public sealed class OralMetenoloneTemporaryStrengthPower : TemporaryStrengthPower
{
	public override AbstractModel OriginModel => ModelDb.Card<OralMetenoloneCard>();

	protected override bool IsPositive => false;
}

public sealed class OxymetholoneTemporaryStrengthPower : TemporaryStrengthPower
{
	public override AbstractModel OriginModel => ModelDb.Card<OxymetholoneCard>();
}

public sealed class WinstrolTemporaryStrengthPower : TemporaryStrengthPower
{
	public override AbstractModel OriginModel => ModelDb.Card<WinstrolCard>();
}
