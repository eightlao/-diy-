using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace HextechRunesrzdiy180;

/// <summary>「清仓大甩卖」（通用）：商人的普通稀有度卡牌、遗物和药水降价 80%，售出后立即补货。</summary>
public sealed class RzdiyHex089Rune : PackHexRune
{
	private const decimal PriceMultiplier = 0.2m;

	public override decimal ModifyMerchantPrice(Player player, MerchantEntry entry, decimal cost)
	{
		return player == Owner && IsCommon(entry) ? cost * PriceMultiplier : cost;
	}

	// 这里只决定要不要补货。补上什么由原版重新随机，与送货员相同，不限于普通稀有度。
	public override bool ShouldRefillMerchantEntry(MerchantEntry entry, Player player)
	{
		return player == Owner && IsCommon(entry);
	}

	private static bool IsCommon(MerchantEntry entry)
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
