namespace HextechRunesrzdiy180;

/// <summary>「发掘」（通用）：拾起时，获得一张发掘。</summary>
public sealed class RzdiyHex085Rune : PackHexRune
{
	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<RzdiyHex085Card>()
	];

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<RzdiyHex085Card>(1);
	}
}
