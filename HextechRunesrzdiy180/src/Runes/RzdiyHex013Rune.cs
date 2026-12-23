using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunesrzdiy180;

/// <summary>将你的所有打击变化为刮削</summary>
public sealed partial class RzdiyHex013Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Scrape>()
	];
	protected override bool IsRoleAllowed(Player player) => IsSilentPlayer(player);

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		List<CardModel> strikes = Owner.Deck.Cards
			.Where(static card => card.IsTransformable && card.IsBasicStrikeOrDefend && card.Type == CardType.Attack)
			.ToList();
		if (strikes.Count == 0)
		{
			return;
		}

		List<CardTransformation> transformations = strikes
			.Select(card => CardTransformUpgradeHelper.CreateFixedReplacementTransformation(
				card,
				Owner.RunState.CreateCard<Scrape>(Owner)))
			.ToList();
		Flash();
		await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout);
	}
}
