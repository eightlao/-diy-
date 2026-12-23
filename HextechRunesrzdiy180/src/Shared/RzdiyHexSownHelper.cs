using MegaCrit.Sts2.Core.Models.Enchantments;

namespace HextechRunesrzdiy180;

internal static class RzdiyHexSownHelper
{
	private const decimal EnchantAmount = 1m;

	internal static void EnchantDeck(Player owner)
	{
		EnchantmentModel canonical = ModelDb.Enchantment<Sown>();
		foreach (CardModel card in owner.Deck.Cards.ToList())
		{
			if (card.Enchantment != null || !canonical.CanEnchant(card))
			{
				continue;
			}

			CardCmd.Enchant<Sown>(card, EnchantAmount);
		}
	}

	internal static bool TryEnchantRewardOptions(Player owner, List<CardCreationResult> cardRewards, RelicModel source)
	{
		EnchantmentModel canonical = ModelDb.Enchantment<Sown>();
		bool changed = false;
		foreach (CardCreationResult cardReward in cardRewards)
		{
			CardModel card = cardReward.Card;
			if (card.Enchantment != null || !canonical.CanEnchant(card))
			{
				continue;
			}

			CardModel enchanted = owner.RunState.CloneCard(card);
			CardCmd.Enchant<Sown>(enchanted, EnchantAmount);
			cardReward.ModifyCard(enchanted, source);
			changed = true;
		}

		return changed;
	}
}
