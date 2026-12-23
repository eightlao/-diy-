using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunesrzdiy180;

/// <summary>获得异蛇之眼，为你卡组里所有未附魔的卡附魔蛇行</summary>
public sealed partial class RzdiyHex027Rune : RzdiyHexBatchRune
{
	public override bool HasUponPickupEffect => true;


	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task AfterObtained()
	{
		if (Owner.GetRelic<SneckoEye>() == null)
		{
			await RelicCmd.Obtain(ModelDb.Relic<SneckoEye>().ToMutable(), Owner);
		}

		EnchantmentModel canonicalEnchantment = ModelDb.Enchantment<Slither>();
		List<CardModel> cards = Owner.Deck.Cards
			.Where(card => card.Enchantment == null && canonicalEnchantment.CanEnchant(card))
			.ToList();
		if (cards.Count == 0)
		{
			return;
		}

		Flash();
		foreach (CardModel card in cards)
		{
			CardCmd.Enchant(canonicalEnchantment.ToMutable(), card, 1m);
		}
	}
}
