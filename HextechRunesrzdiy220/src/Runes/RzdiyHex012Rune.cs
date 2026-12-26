using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Models.Potions;
using MegaCrit.Sts2.Core.Saves;

namespace HextechRunesrzdiy220;

/// <summary>「谜之药剂」（通用）：奖励里的药水和商店售卖的药水都是混沌药水。</summary>
public sealed class RzdiyHex012Rune : PackHexRune
{
	// 闪电战商店的药水也以奖励形式发放，同样经过这里。
	public override bool TryModifyRewards(Player player, List<Reward> rewards, AbstractRoom? room)
	{
		if (player != Owner)
		{
			return false;
		}

		bool changed = false;
		for (int i = 0; i < rewards.Count; i++)
		{
			if (rewards[i] is PotionReward)
			{
				rewards[i] = new PotionReward(ModelDb.Potion<EntropicBrew>().ToMutable(), player);
				changed = true;
			}
		}

		return changed;
	}

	public override Task AfterModifyingRewards()
	{
		Flash();
		return Task.CompletedTask;
	}

	private static void ReplaceForHolder(MerchantPotionEntry entry)
	{
		if (entry.Player.GetRelic<RzdiyHex012Rune>() == null || VanillaMembers.SetMerchantPotion is not { } setPotion)
		{
			return;
		}

		PotionModel potion = ModelDb.Potion<EntropicBrew>().ToMutable();
		setPotion.Invoke(entry, [potion]);
		entry.CalcCost();
		SaveManager.Instance.MarkPotionAsSeen(potion);
	}

	/// <summary>普通商店进货后换成混沌药水。</summary>
	[HarmonyPatch(typeof(MerchantInventory), nameof(MerchantInventory.CreateForNormalMerchant), typeof(Player))]
	[PackPatch("rune.rzdiy-012.chaos-shop-potions", "谜之药剂", Hexes = [typeof(RzdiyHex012Rune)])]
	private static class ChaosShopPotionsPatch
	{
		[HarmonyPostfix]
		private static void Postfix(MerchantInventory __result)
		{
			foreach (MerchantPotionEntry entry in __result.PotionEntries)
			{
				ReplaceForHolder(entry);
			}
		}
	}

	/// <summary>买走后补货（送货员等）时，补上的也是混沌药水。</summary>
	[HarmonyPatch(typeof(MerchantPotionEntry), "RestockAfterPurchase", typeof(MerchantInventory))]
	[PackPatch("rune.rzdiy-012.chaos-shop-restock", "谜之药剂", Hexes = [typeof(RzdiyHex012Rune)])]
	private static class ChaosShopRestockPatch
	{
		[HarmonyPostfix]
		private static void Postfix(MerchantPotionEntry __instance)
		{
			ReplaceForHolder(__instance);
		}
	}
}
