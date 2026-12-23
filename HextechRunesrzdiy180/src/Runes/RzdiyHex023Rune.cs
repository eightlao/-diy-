namespace HextechRunesrzdiy180;

/// <summary>获得一张勤学精进</summary>
public sealed partial class RzdiyHex023Rune : RzdiyHexBatchRune
{
	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<RzdiyLessonLearnedCard>()
	];

	protected override bool IsRoleAllowed(Player player) => !IsNetworkMultiplayer();

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<RzdiyLessonLearnedCard>(1);
	}
}
