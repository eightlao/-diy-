using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunesrzdiy220;

/// <summary>「永恒之火」（战士）：拾起时，从牌组中选择任意张牌，将其变化为灼伤。你抽到状态牌或诅咒牌时，对所有敌人造成 6 点伤害；抽到状态牌时，再抽 2 张牌。</summary>
public sealed class EternalFlameRune : PackHexRune
{
	private const decimal StatusOrCurseDamage = 6m;
	private const int StatusDrawCount = 2;

	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Burn>()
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
			.Select(card => CardTransformUpgradeHelper.CreateFixedReplacementTransformation(card, Owner.RunState.CreateCard<Burn>(Owner)))
			.ToList();
		if (transformations.Count > 0)
		{
			Flash();
			await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout);
		}
	}

	public override async Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
	{
		if (card.Owner != Owner
			|| card.Type is not (CardType.Status or CardType.Curse)
			|| Owner.Creature.IsDead
			|| Owner.Creature.CombatState is not { } combatState)
		{
			return;
		}

		Flash();
		if (combatState.HittableEnemies.Count > 0)
		{
			await CreatureCmd.Damage(choiceContext, combatState.HittableEnemies, StatusOrCurseDamage, ValueProp.Unpowered, Owner.Creature);
		}

		if (card.Type == CardType.Status && !Owner.Creature.IsDead && !CombatManager.Instance.IsOverOrEnding)
		{
			await CardPileCmd.Draw(choiceContext, StatusDrawCount, Owner);
		}
	}

	private static bool CanTransform(CardModel card)
	{
		return card.IsTransformable && card is not Burn;
	}
}
