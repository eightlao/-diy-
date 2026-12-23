using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunesrzdiy180;

/// <summary>将你的所有攻击牌变化为地狱之刃+</summary>
public sealed partial class RzdiyHex037Rune : RzdiyHexBatchRune
{
	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<InfernalBlade>(upgrade: true)
	];

	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task AfterObtained()
	{
		List<CardModel> cards = Owner.Deck.Cards
			.Where(static card => card.Type == CardType.Attack && card.IsTransformable)
			.ToList();
		if (cards.Count == 0)
		{
			await RzdiyHex040AssemblyHelper.TryAssemble(Owner);
			return;
		}

		List<CardTransformation> transformations = cards
			.Select(card => new CardTransformation(
				card,
				RzdiyHexBatch024046Helper.CreateMaxUpgradedCard<InfernalBlade>(Owner)))
			.ToList();
		Flash();
		await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout);
		await RzdiyHex040AssemblyHelper.TryAssemble(Owner);
	}
}
