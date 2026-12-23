using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunesrzdiy180;

/// <summary>
/// 问心无愧（通用，白银）：拾起时，从牌组中选择任意张可变化的牌，将其变化为愧疚。
/// </summary>
public sealed class ClearConscienceRune : HextechRelicBase
{
	public override bool HasUponPickupEffect => true;

	public override bool IsAvailableForPlayer(Player player)
	{
		return true;
	}

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Guilty>()
	];

	public override async Task AfterObtained()
	{
		List<CardModel> transformableCards = Owner.Deck.Cards
			.Where(CanTransformToGuilty)
			.ToList();
		if (transformableCards.Count == 0)
		{
			return;
		}

		IEnumerable<CardModel> selected = await CardSelectCmd.FromDeckGeneric(
			Owner,
			new CardSelectorPrefs(CardSelectorPrefs.TransformSelectionPrompt, 0, transformableCards.Count)
			{
				Cancelable = true,
				RequireManualConfirmation = true
			},
			CanTransformToGuilty);

		List<CardTransformation> transformations = selected
			.Select(card => CardTransformUpgradeHelper.CreateFixedReplacementTransformation(
				card,
				Owner.RunState.CreateCard<Guilty>(Owner)))
			.ToList();
		if (transformations.Count == 0)
		{
			return;
		}

		Flash();
		await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout);
	}

	private static bool CanTransformToGuilty(CardModel card)
	{
		return card.IsTransformable && card is not Guilty;
	}
}
