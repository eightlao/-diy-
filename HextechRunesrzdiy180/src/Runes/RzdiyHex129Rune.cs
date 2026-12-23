namespace HextechRunesrzdiy180;

/// <summary>「散热片」（故障机器人）：拾起时将一张散热片加入牌组。</summary>
public sealed class RzdiyHex129Rune : PackHexRune
{
	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<RzdiyHex129Card>()
	];

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<RzdiyHex129Card>(1);
	}
}
