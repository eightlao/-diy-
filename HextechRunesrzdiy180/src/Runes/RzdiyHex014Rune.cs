using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunesrzdiy180;

/// <summary>「打击？」（战士）：拾起时获得先制打击+、雕琢打击+和陨石打击+。</summary>
public sealed class RzdiyHex014Rune : PackHexRune
{
	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<LeadingStrike>(upgrade: true),
		HoverTipFactory.FromCard<SculptingStrike>(upgrade: true),
		HoverTipFactory.FromCard<MeteorStrike>(upgrade: true)
	];

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<LeadingStrike>(1, Upgrade);
		await AddCardCopiesToDeckOrHand<SculptingStrike>(1, Upgrade);
		await AddCardCopiesToDeckOrHand<MeteorStrike>(1, Upgrade);
	}

	private static void Upgrade(CardModel card) => CardCmd.Upgrade(card, CardPreviewStyle.None);
}
