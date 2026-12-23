using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunesrzdiy180;

/// <summary>选择任意张攻击牌，其变化为小刀</summary>
public sealed partial class RzdiyHex105Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Shiv>()
	];
	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		List<CardModel> attacks = Owner.Deck.Cards
			.Where(static card => card.Type == CardType.Attack && card.IsTransformable)
			.ToList();
		if (attacks.Count == 0)
		{
			return;
		}

		IEnumerable<CardModel> selected = await CardSelectCmd.FromDeckGeneric(
			Owner,
			new CardSelectorPrefs(CardSelectorPrefs.TransformSelectionPrompt, 0, attacks.Count)
			{
				Cancelable = true,
				RequireManualConfirmation = true
			},
			static card => card.Type == CardType.Attack && card.IsTransformable);
		List<CardTransformation> transformations = selected
			.Select(card => new CardTransformation(card, Owner.RunState.CreateCard<Shiv>(Owner)))
			.ToList();
		if (transformations.Count == 0)
		{
			return;
		}

		Flash();
		await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout);
	}
}
