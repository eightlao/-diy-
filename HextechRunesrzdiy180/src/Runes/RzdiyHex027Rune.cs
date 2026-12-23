using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunesrzdiy180;

/// <summary>「异蛇教徒」（通用）：拾起时获得异蛇之眼（已有则不重复获得），并为牌组里所有没有附魔的牌附魔蛇行。</summary>
public sealed class RzdiyHex027Rune : PackHexRune
{
	private const decimal SlitherAmount = 1m;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		if (Owner.GetRelic<SneckoEye>() == null)
		{
			await RelicCmd.Obtain<SneckoEye>(Owner);
		}

		List<CardModel> cards = Owner.Deck.Cards
			.Where(static card => card.Enchantment == null && ModelDb.Enchantment<Slither>().CanEnchant(card))
			.ToList();
		if (cards.Count == 0)
		{
			return;
		}

		Flash();
		foreach (CardModel card in cards)
		{
			CardCmd.Enchant<Slither>(card, SlitherAmount);
		}
	}
}
