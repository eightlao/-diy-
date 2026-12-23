using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace HextechRunesrzdiy180;

/// <summary>商人售卖的普通稀有度货物价格减少80%，并且在售卖后会立即补货</summary>
public sealed partial class RzdiyHex089Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	private const decimal DiscountMultiplier = 0.2m;

	public override decimal ModifyMerchantPrice(Player player, MerchantEntry entry, decimal cost)
	{
		if (player != Owner || !IsCommonRarityGoods(entry))
		{
			return cost;
		}

		return cost * DiscountMultiplier;
	}

	public override bool ShouldRefillMerchantEntry(MerchantEntry entry, Player player)
	{
		return player == Owner && IsCommonRarityGoods(entry);
	}

	private static bool IsCommonRarityGoods(MerchantEntry entry)
	{
		return entry switch
		{
			MerchantCardEntry card => card.CreationResult?.Card.Rarity == CardRarity.Common,
			MerchantRelicEntry relic => relic.Model?.Rarity == RelicRarity.Common,
			MerchantPotionEntry potion => potion.Model?.Rarity == PotionRarity.Common,
			_ => false
		};
	}
}
