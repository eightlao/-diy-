using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunesrzdiy220;

/// <summary>「问心无愧」（通用）：拾起时，从牌组中选择任意张牌，将其变化为愧疚。</summary>
public sealed class ClearConscienceRune : PackHexRune
{
	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Guilty>()
	];

	public override async Task AfterObtained()
	{
		int selectable = Owner.Deck.Cards.Count(CanTransform);
		if (selectable == 0)
		{
			return;
		}

		CardSelectorPrefs prefs = new(CardSelectorPrefs.TransformSelectionPrompt, 0, selectable)
		{
			Cancelable = true,
			RequireManualConfirmation = true
		};
		List<CardTransformation> transformations = (await CardSelectCmd.FromDeckGeneric(Owner, prefs, CanTransform))
			.Select(card => CardTransformUpgradeHelper.CreateFixedReplacementTransformation(card, Owner.RunState.CreateCard<Guilty>(Owner)))
			.ToList();
		if (transformations.Count > 0)
		{
			Flash();
			await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout);
		}
	}

	private static bool CanTransform(CardModel card)
	{
		return card.IsTransformable && card is not Guilty;
	}
}
