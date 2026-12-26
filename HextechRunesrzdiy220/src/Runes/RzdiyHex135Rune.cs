namespace HextechRunesrzdiy220;

/// <summary>「斋戒」（通用）：拾起时将一张斋戒加入牌组。</summary>
public sealed class RzdiyHex135Rune : PackHexRune
{
	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<RzdiyHex135Card>()
	];

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<RzdiyHex135Card>(1);
	}
}
