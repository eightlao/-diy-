using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunesrzdiy180;

/// <summary>获得先制打击+，雕琢打击+，陨石打击+</summary>
public sealed partial class RzdiyHex014Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<LeadingStrike>(upgrade: true),
		HoverTipFactory.FromCard<SculptingStrike>(upgrade: true),
		HoverTipFactory.FromCard<MeteorStrike>(upgrade: true)
	];
	protected override bool IsRoleAllowed(Player player) => IsIroncladPlayer(player);

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<LeadingStrike>(1, static card => CardCmd.Upgrade(card, CardPreviewStyle.None));
		await AddCardCopiesToDeckOrHand<SculptingStrike>(1, static card => CardCmd.Upgrade(card, CardPreviewStyle.None));
		await AddCardCopiesToDeckOrHand<MeteorStrike>(1, static card => CardCmd.Upgrade(card, CardPreviewStyle.None));
	}
}
