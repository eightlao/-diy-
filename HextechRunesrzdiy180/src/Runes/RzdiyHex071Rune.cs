using MegaCrit.Sts2.Core.Models.Enchantments;

namespace HextechRunesrzdiy180;

/// <summary>「真.铁斩波」（通用）：拾起时为牌组中所有可附魔的打击附魔伶俐 6；只在前两幕、且有可附魔的打击时出现。</summary>
/// <remarks>“打击”按卡牌标签认定，包括剑柄打击等所有打击类牌。</remarks>
public sealed class RzdiyHex071Rune : PackHexRune
{
	private const int EnchantAmount = 6;

	public override bool HasUponPickupEffect => true;

	protected override bool IsSelectable(Player player)
	{
		return player.RunState.CurrentActIndex < 2 && GetEnchantableStrikes(player).Any();
	}

	public override Task AfterObtained()
	{
		List<CardModel> strikes = GetEnchantableStrikes(Owner).ToList();
		if (strikes.Count > 0)
		{
			foreach (CardModel card in strikes)
			{
				CardCmd.Enchant<Adroit>(card, EnchantAmount);
			}

			Flash();
		}

		return Task.CompletedTask;
	}

	private static IEnumerable<CardModel> GetEnchantableStrikes(Player player)
	{
		Adroit adroit = ModelDb.Enchantment<Adroit>();
		return player.Deck.Cards.Where(card => card.Tags.Contains(CardTag.Strike) && adroit.CanEnchant(card));
	}
}
