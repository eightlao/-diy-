namespace HextechRunesrzdiy220;

/// <summary>「耗尽」（故障机器人）：拾起时获得一张耗尽。</summary>
public sealed class RzdiyHex001Rune : PackHexRune
{
	protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<RzdiyConsumeCard>()];

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<RzdiyConsumeCard>(1);
	}
}
