using MegaCrit.Sts2.Core.CardSelection;

namespace HextechRunesrzdiy180;

/// <summary>「压片战争」（通用）：拾起时可以移除牌组里至多一半的牌，每移除一张，最大生命加 3。</summary>
public sealed class RzdiyHex051Rune : PackHexRune
{
	private const decimal MaxHpPerRemovedCard = 3m;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		int maxRemoval = Owner.Deck.Cards.Count / 2;
		if (maxRemoval == 0)
		{
			return;
		}

		List<CardModel> cards = (await CardSelectCmd.FromDeckForRemoval(
			Owner,
			new CardSelectorPrefs(CardSelectorPrefs.RemoveSelectionPrompt, 0, maxRemoval)
			{
				Cancelable = true,
				RequireManualConfirmation = true
			})).ToList();
		if (cards.Count == 0)
		{
			return;
		}

		Flash();
		foreach (CardModel card in cards)
		{
			await CardPileCmd.RemoveFromDeck(card);
			await CreatureCmd.GainMaxHp(Owner.Creature, MaxHpPerRemovedCard);
		}
	}
}
