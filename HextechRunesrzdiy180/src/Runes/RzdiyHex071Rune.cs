using MegaCrit.Sts2.Core.Models.Enchantments;

namespace HextechRunesrzdiy180;

/// <summary>为你的所有打击附魔:伶俐6（仅当牌组存在可附魔打击时才会出现）</summary>
public sealed partial class RzdiyHex071Rune : RzdiyHexBatchRune
{
	private const int EnchantAmount = 6;

	// 2026-12-22 round129：没有打击，或所有打击都已附魔/不可附魔（没有可接受伶俐的打击）时，本海克斯不出现在选择池。
	// 条件与 AfterObtained 的候选判定共用 CanEnchantStrike，避免“会出现但拿到没效果”。
	protected override bool IsRoleAllowed(Player player)
		=> player.RunState.CurrentActIndex < 2 && HasEnchantableStrike(player);

	internal static bool HasEnchantableStrike(Player player)
	{
		EnchantmentModel canonical = ModelDb.Enchantment<Adroit>();
		return player.Deck.Cards.Any(card => CanEnchantStrike(card, canonical));
	}

	private static bool CanEnchantStrike(CardModel card, EnchantmentModel canonical)
		=> card.Tags.Contains(CardTag.Strike) && card.Enchantment == null && canonical.CanEnchant(card);

	public override bool HasUponPickupEffect => true;

	// “打击”按原版 CardTag.Strike 判定（含剑柄打击等所有打击类牌）。
	public override Task AfterObtained()
	{
		EnchantmentModel canonical = ModelDb.Enchantment<Adroit>();
		bool changed = false;
		foreach (CardModel card in Owner.Deck.Cards.ToList())
		{
			if (!CanEnchantStrike(card, canonical))
			{
				continue;
			}

			CardCmd.Enchant<Adroit>(card, EnchantAmount);
			changed = true;
		}

		if (changed)
		{
			Flash();
		}

		return Task.CompletedTask;
	}
}
