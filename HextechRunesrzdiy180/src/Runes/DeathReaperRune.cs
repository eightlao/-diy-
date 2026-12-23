namespace HextechRunesrzdiy180;

/// <summary>「死亡收割」（战士）：拾起时获得一张死亡收割。</summary>
public sealed class DeathReaperRune : PackHexRune
{
	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new CardsVar(1)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<DeathReaperCard>()
	];

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<DeathReaperCard>(DynamicVars.Cards.IntValue);
	}
}
