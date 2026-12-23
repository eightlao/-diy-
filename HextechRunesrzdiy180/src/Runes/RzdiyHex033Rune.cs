using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunesrzdiy180;

/// <summary>将你的所有攻击牌全部变化为交锋</summary>
public sealed partial class RzdiyHex033Rune : RzdiyHexBatchRune
{
	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Clash>()
	];

	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task AfterObtained()
	{
		List<CardModel> cards = Owner.Deck.Cards
			.Where(static card => card.Type == CardType.Attack && card.IsTransformable)
			.ToList();
		if (cards.Count == 0)
		{
			return;
		}

		List<CardTransformation> transformations = cards
			.Select(card => CardTransformUpgradeHelper.CreateFixedReplacementTransformation(
				card,
				Owner.RunState.CreateCard<Clash>(Owner)))
			.ToList();
		Flash();
		await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout);
	}
}
