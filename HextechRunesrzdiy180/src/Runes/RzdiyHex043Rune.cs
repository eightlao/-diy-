using MegaCrit.Sts2.Core.Entities.Merchant;

namespace HextechRunesrzdiy180;

/// <summary>你的属性锻造器费用为0，你在每个商店最多购买4个属性锻造器。</summary>
public sealed partial class RzdiyHex043Rune : RzdiyHexBatchRune
{
	private const int MaxForgePurchasesPerShop = 4;
	private const int ForgeShopPrice = 0;

	protected override bool IsRoleAllowed(Player player) => true;

	// “属性锻造器”= 主模组的商店随机属性锻造器条目（RandomForgeShopRelic）；{Price} 说明文字与实付价都取自它的 DynamicVars。
	// 只改当前拥有本符文的玩家，按持有者逐个生效（不再使用全局售价修正器，避免联机时连累队友）。
	public override decimal ModifyMerchantPrice(Player player, MerchantEntry entry, decimal cost)
	{
		if (player == Owner && entry is MerchantRelicEntry { Model: RandomForgeShopRelic shopRelic })
		{
			shopRelic.SetDisplayedPrice(ForgeShopPrice);
			return ForgeShopPrice;
		}

		return cost;
	}

	// 每个商店的“随机锻造器”条目购买次数记在 RandomForgeShopRelic.PurchaseCount（主模组每次购买成功后 +1，新商店是新实例）。
	// 超过 4 次时在原版购买入口前拦下（主模组 0.113+ 的随机锻造器购买外层的统一入口就是它）。
	[HarmonyPatch(typeof(MerchantEntry), nameof(MerchantEntry.OnTryPurchaseUnsynchronized))]
	private static class ForgePurchaseLimitPatch
	{
		[HarmonyPrefix]
		private static bool Prefix(MerchantEntry __instance, ref Task<bool> __result)
		{
			if (__instance is not MerchantRelicEntry { Model: RandomForgeShopRelic shopRelic })
			{
				return true;
			}

			Player player = __instance.Player;
			if (player.GetRelic<RzdiyHex043Rune>() == null
				|| shopRelic.PurchaseCount < MaxForgePurchasesPerShop)
			{
				return true;
			}

			__instance.InvokePurchaseFailed(PurchaseStatus.FailureOutOfStock);
			__result = Task.FromResult(false);
			return false;
		}
	}
}
