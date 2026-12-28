using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;

namespace HextechRunesrzdiy220;

/// <summary>「超前消费」（通用）：商店的随机属性锻造器不花金币，每个商店最多购买 5 个。</summary>
public sealed class RzdiyHex043Rune : PackHexRune
{
	private const int ForgePrice = 0;
	internal const int MaxForgePurchasesPerShop = 5;
	internal static int PurchaseLimit => MaxForgePurchasesPerShop;

	public override decimal ModifyMerchantPrice(Player player, MerchantEntry entry, decimal cost)
	{
		return player == Owner && entry is MerchantRelicEntry { Model: RandomForgeShopRelic } ? ForgePrice : cost;
	}

	/// <summary>货位是持有者的随机属性锻造器时返回它，否则为 null。</summary>
	private static RandomForgeShopRelic? GetHolderForge(MerchantEntry entry)
	{
		return entry is MerchantRelicEntry { Model: RandomForgeShopRelic forge } && entry.Player.GetRelic<RzdiyHex043Rune>() != null
			? forge
			: null;
	}

	/// <summary>买满 5 个后按售罄处理。购买次数由本体记在货架的锻造器上，每个商店重新计。</summary>
	/// <remarks>原版没有“能否购买”的 Hook，把货位改成缺货又会让它从货架上消失，因此只在买满后跳过购买。</remarks>
	[HarmonyPatch(typeof(MerchantEntry), nameof(MerchantEntry.OnTryPurchaseUnsynchronized), typeof(MerchantInventory), typeof(bool))]
	[PackPatch("rune.rzdiy-043.purchase-limit", "超前消费", Hexes = [typeof(RzdiyHex043Rune)])]
	private static class PurchaseLimitPatch
	{
		[HarmonyPrefix]
		[HarmonyPriority(Priority.Low)]
		private static bool Prefix(MerchantEntry __instance, ref Task<bool> __result)
		{
			if (GetHolderForge(__instance) is not { PurchaseCount: >= MaxForgePurchasesPerShop })
			{
				return true;
			}

			__instance.InvokePurchaseFailed(PurchaseStatus.FailureOutOfStock);
			__result = Task.FromResult(false);
			return false;
		}
	}

	/// <summary>锻造器说明里的售价也显示为 0。</summary>
	/// <remarks>本体每次查价都会把说明里的售价写回配置值，所以在生成说明之前才改。</remarks>
	[HarmonyPatch]
	[PackPatch("rune.rzdiy-043.displayed-price", "超前消费", Hexes = [typeof(RzdiyHex043Rune)], Optional = true)]
	private static class DisplayedPricePatch
	{
		[HarmonyTargetMethods]
		private static IEnumerable<MethodBase> TargetMethods()
		{
			yield return AccessTools.DeclaredMethod(typeof(NMerchantRelic), "CreateHoverTip");
			yield return AccessTools.DeclaredMethod(typeof(NMerchantRelic), "OnPreview");
		}

		[HarmonyPrefix]
		private static void Prefix(NMerchantRelic __instance)
		{
			GetHolderForge(__instance.Entry)?.SetDisplayedPrice(ForgePrice);
		}
	}
}
