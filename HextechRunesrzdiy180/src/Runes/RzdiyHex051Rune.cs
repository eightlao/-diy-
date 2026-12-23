using MegaCrit.Sts2.Core.CardSelection;

namespace HextechRunesrzdiy180;

/// <summary>获得时可以移除牌组中一半的牌，每移除一张获得3点最大生命</summary>
public sealed partial class RzdiyHex051Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		int maxRemoval = Owner.Deck.Cards.Count / 2;
		if (maxRemoval <= 0)
		{
			return;
		}

		IEnumerable<CardModel> chosen = await CardSelectCmd.FromDeckForRemoval(
			Owner,
			new CardSelectorPrefs(CardSelectorPrefs.RemoveSelectionPrompt, 0, maxRemoval)
			{
				Cancelable = true,
				RequireManualConfirmation = true
			});
		List<CardModel> cards = chosen.Take(maxRemoval).ToList();
		if (cards.Count == 0)
		{
			return;
		}

		Flash();
		foreach (CardModel card in cards)
		{
			await CardPileCmd.RemoveFromDeck(card);
			await CreatureCmd.GainMaxHp(Owner.Creature, 3m);
		}
	}
}
