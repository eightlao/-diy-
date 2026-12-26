namespace HextechRunesrzdiy220;

/// <summary>「勤学精进」（通用，仅单人）：拾起时获得一张勤学精进。</summary>
public sealed class RzdiyHex023Rune : PackHexRune
{
	protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<RzdiyLessonLearnedCard>()];

	public override bool HasUponPickupEffect => true;

	protected override bool IsSelectable(Player player) => !IsNetworkMultiplayer();

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<RzdiyLessonLearnedCard>(1);
	}
}
