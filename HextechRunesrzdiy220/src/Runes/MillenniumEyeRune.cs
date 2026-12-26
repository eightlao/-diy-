using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Localization;

namespace HextechRunesrzdiy220;

/// <summary>「千年眼」（通用）：战斗开始时，从抽牌堆中选择 2 张牌加入手牌。</summary>
public sealed class MillenniumEyeRune : PackHexRune
{
	private static readonly LocString SelectDrawPrompt = new("card_selection", "HEXTECH_TO_DRAW");

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new CardsVar(2)
	];

	public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, HextechCombatState combatState)
	{
		if (player != Owner || Owner.Creature.IsDead || !IsOwnersFirstTurn || CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}

		CardPile drawPile = PileType.Draw.GetPile(Owner);
		int handSpace = CardPile.MaxCardsInHand - PileType.Hand.GetPile(Owner).Cards.Count;
		int count = Math.Min(DynamicVars.Cards.IntValue, handSpace);
		if (count <= 0 || drawPile.Cards.Count == 0)
		{
			return;
		}

		List<CardModel> chosen = (await CardSelectCmd.FromCombatPile(choiceContext, drawPile, Owner, new CardSelectorPrefs(SelectDrawPrompt, count)))
			.Where(card => card.Pile == drawPile)
			.Take(count)
			.ToList();
		if (chosen.Count == 0)
		{
			return;
		}

		Flash();
		foreach (CardModel card in chosen)
		{
			await CardPileCmd.Add(card, PileType.Hand, CardPilePosition.Top, this);
		}
	}
}
