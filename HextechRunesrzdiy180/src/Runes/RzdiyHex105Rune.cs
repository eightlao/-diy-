using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunesrzdiy180;

/// <summary>「无尽刀刃」（通用）：拾起时，选择任意张攻击牌，将其变化为小刀。</summary>
public sealed class RzdiyHex105Rune : PackHexRune
{
	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Shiv>()
	];

	public override async Task AfterObtained()
	{
		int candidates = Owner.Deck.Cards.Count(IsTransformableAttack);
		if (candidates == 0)
		{
			return;
		}

		CardSelectorPrefs prefs = new(CardSelectorPrefs.TransformSelectionPrompt, 0, candidates)
		{
			Cancelable = true,
			RequireManualConfirmation = true
		};
		List<CardTransformation> transformations = (await CardSelectCmd.FromDeckGeneric(Owner, prefs, IsTransformableAttack))
			.Select(card => new CardTransformation(card, Owner.RunState.CreateCard<Shiv>(Owner)))
			.ToList();
		if (transformations.Count > 0)
		{
			Flash();
			await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout);
		}
	}

	private static bool IsTransformableAttack(CardModel card)
	{
		return card.Type == CardType.Attack && card.IsTransformable;
	}
}
