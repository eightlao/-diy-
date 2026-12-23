namespace HextechRunesrzdiy180;

// 「真·九龙之力」里给予临时力量的四张牌。各用各的能力，悬停时才能显示正确的来源牌。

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
