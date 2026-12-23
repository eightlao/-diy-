using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunesrzdiy180;

/// <summary>
/// 永恒之火：获得时把牌组中任意张牌变为原版灼伤；抽到状态或诅咒牌时对所有敌人造成伤害，抽到状态牌时额外抽牌。
/// </summary>
public sealed class EternalFlameRune : HextechRelicBase
{
	private const decimal StatusOrCurseDamage = 6m;
	private const int StatusDrawCount = 2;

	public override bool HasUponPickupEffect => true;

	public override bool IsAvailableForPlayer(Player player) => IsIroncladPlayer(player);

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Burn>()
	];

	public override async Task AfterObtained()
	{
		List<CardModel> transformableCards = Owner.Deck.Cards
			.Where(CanTransformToBurn)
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
			CanTransformToBurn);

		List<CardTransformation> transformations = selected
			.Select(card => CardTransformUpgradeHelper.CreateFixedReplacementTransformation(
				card,
				Owner.RunState.CreateCard<Burn>(Owner)))
			.ToList();
		if (transformations.Count == 0)
		{
			return;
		}

		Flash();
		await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout);
	}

	public override async Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
	{
		if (card.Owner != Owner || Owner.Creature.IsDead)
		{
			return;
		}

		if (card.Type is not (CardType.Status or CardType.Curse))
		{
			return;
		}

		HextechCombatState? combatState = Owner.Creature.CombatState;
		if (combatState == null)
		{
			return;
		}

		Flash();
		if (combatState.HittableEnemies.Count > 0)
		{
			await CreatureCmd.Damage(choiceContext, combatState.HittableEnemies, StatusOrCurseDamage, ValueProp.Unpowered, Owner.Creature);
		}

		if (card.Type == CardType.Status)
		{
			await CardPileCmd.Draw(choiceContext, StatusDrawCount, Owner, fromHandDraw: false);
		}
	}

	private static bool CanTransformToBurn(CardModel card)
	{
		return card.IsTransformable && card is not Burn;
	}
}
