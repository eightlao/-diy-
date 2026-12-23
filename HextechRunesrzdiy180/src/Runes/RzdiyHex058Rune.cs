using MegaCrit.Sts2.Core.Entities.Merchant;

namespace HextechRunesrzdiy180;

/// <summary>「回收利用」（通用）：商店移除卡牌的价格不再上涨；每移除一张牌组里的牌，获得 50 金币和 3 点最大生命值。</summary>
public sealed class RzdiyHex058Rune : PackHexRune
{
	private const decimal GoldPerRemoval = 50m;
	private const decimal MaxHpPerRemoval = 3m;

	public override async Task BeforeCardRemoved(CardModel card)
	{
		if (card.Owner != Owner)
		{
			return;
		}

		Flash();
		await PlayerCmd.GainGold(GoldPerRemoval, Owner);
		await CreatureCmd.GainMaxHp(Owner.Creature, MaxHpPerRemoval);
	}

	/// <summary>从基础价里扣掉按移除次数上涨的部分。</summary>
	/// <remarks>改的是折扣之前的基础价，其他折扣和加价照常在它上面计算，与 Hook 的先后无关。</remarks>
	[HarmonyPatch(typeof(MerchantCardRemovalEntry), nameof(MerchantCardRemovalEntry.CalcCost))]
	[PackPatch("rune.rzdiy-058.removal-price", "回收利用", Hexes = [typeof(RzdiyHex058Rune)])]
	private static class RemovalPricePatch
	{
		[HarmonyPostfix]
		private static void Postfix(MerchantCardRemovalEntry __instance)
		{
			Player player = __instance.Player;
			if (player.GetRelic<RzdiyHex058Rune>() != null && VanillaMembers.MerchantEntryCost?.GetValue(__instance) is int cost)
			{
				int increase = MerchantCardRemovalEntry.PriceIncrease * player.ExtraFields.CardShopRemovalsUsed;
				VanillaMembers.MerchantEntryCost.SetValue(__instance, Math.Max(0, cost - increase));
			}
		}
	}
}
