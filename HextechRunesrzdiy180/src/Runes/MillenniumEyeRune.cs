using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Localization;

namespace HextechRunesrzdiy180;

/// <summary>
/// 千年眼（通用，白银）：战斗开始时，从抽牌堆中选择 2 张牌放入手牌。
/// </summary>
public sealed class MillenniumEyeRune : HextechRelicBase
{
	private static readonly LocString SelectDrawPrompt = new("card_selection", "HEXTECH_TO_DRAW");

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new CardsVar(2)
	];

	public override bool IsAvailableForPlayer(Player player)
	{
		return true;
	}

	public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, HextechCombatState combatState)
	{
		if (player != Owner
			|| Owner.Creature.IsDead
			|| !IsOwnersFirstTurn
			|| CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}

		CardPile hand = PileType.Hand.GetPile(Owner);
		CardPile drawPile = PileType.Draw.GetPile(Owner);
		int handSpace = Math.Max(0, CardPile.MaxCardsInHand - hand.Cards.Count);
		int count = Math.Min(DynamicVars.Cards.IntValue, handSpace);
		if (count <= 0 || drawPile.Cards.Count == 0)
		{
			return;
		}

		await CardPileCmd.ShuffleIfNecessary(choiceContext, Owner);
		IEnumerable<CardModel> chosen = await CardSelectCmd.FromCombatPile(
			choiceContext,
			drawPile,
			Owner,
			new CardSelectorPrefs(SelectDrawPrompt, count));
		List<CardModel> cards = chosen
			.Where(card => card.Pile == drawPile)
			.Take(count)
			.ToList();
		if (cards.Count == 0)
		{
			return;
		}

		Flash();
		foreach (CardModel card in cards)
		{
			await CardPileCmd.Add(card, PileType.Hand, CardPilePosition.Top, this);
		}
	}
}
