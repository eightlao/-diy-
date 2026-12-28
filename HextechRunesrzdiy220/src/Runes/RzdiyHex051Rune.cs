using MegaCrit.Sts2.Core.CardSelection;

namespace HextechRunesrzdiy220;

/// <summary>「压片战争」（通用）：拾起时可以移除牌组里至多一半的牌，每移除一张，最大生命加 2。</summary>
public sealed class RzdiyHex051Rune : PackHexRune
{
	internal static readonly decimal MaxHpPerRemovedCard = 2m;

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
