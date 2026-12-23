using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Models.Potions;
using MegaCrit.Sts2.Core.Saves;

namespace HextechRunesrzdiy180;

/// <summary>你战斗掉落以及商店售卖的所有药剂，都会是混沌药剂。</summary>
public sealed partial class RzdiyHex012Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override bool TryModifyRewards(Player player, List<Reward> rewards, AbstractRoom? room)
	{
		if (player != Owner || rewards.Count == 0)
		{
			return false;
		}

		bool modified = false;
		for (int i = 0; i < rewards.Count; i++)
		{
			if (rewards[i] is not PotionReward)
			{
				continue;
			}

			rewards[i] = new PotionReward(ModelDb.Potion<EntropicBrew>().ToMutable(), player);
			modified = true;
		}

		if (modified)
		{
			Flash();
		}

		return modified;
	}

	private static void ReplaceWithChaosPotion(MerchantPotionEntry entry)
	{
		try
		{
			FieldInfo? modelField = typeof(MerchantPotionEntry)
				.GetFields(BindingFlags.Instance | BindingFlags.NonPublic)
				.FirstOrDefault(static field => field.FieldType == typeof(PotionModel));
			if (modelField == null)
			{
				return;
			}

			PotionModel potion = ModelDb.Potion<EntropicBrew>().ToMutable();
			modelField.SetValue(entry, potion);
			entry.CalcCost();
			SaveManager.Instance.MarkPotionAsSeen(potion);
		}
		catch (Exception ex)
		{
			HextechRunesrzdiy180.PackLog.Warn("RzdiyHex012", $"Shop potion replacement failed: {ex.GetType().Name}: {ex.Message}");
		}
	}

	// 原版 MerchantInventory.CreateForNormalMerchant 是公开入口，造完货架（Setup 已分配 Id/事件）后
	// 把药水条目的 Model 换成混沌药水。仅当该玩家持有本海克斯时生效，不触碰其他玩家/其他局。
	[HarmonyPatch(typeof(MerchantInventory), nameof(MerchantInventory.CreateForNormalMerchant), typeof(Player))]
	[PackPatch("rune.rzdiy-012.chaos-shop-potions", "谜之药剂", Hexes = [typeof(RzdiyHex012Rune)])]
	private static class ChaosShopPotionsPatch
	{
		[HarmonyPostfix]
		private static void Postfix(Player player, MerchantInventory __result)
		{
			if (player.GetRelic<RzdiyHex012Rune>() == null || __result == null)
			{
				return;
			}

			foreach (MerchantPotionEntry entry in __result.PotionEntries)
			{
				ReplaceWithChaosPotion(entry);
			}
		}
	}

	// 买走药水后原版会 RestockAfterPurchase → FillSlot 重新随机；这里再换回混沌药水。
	[HarmonyPatch(typeof(MerchantPotionEntry), "RestockAfterPurchase", typeof(MerchantInventory))]
	[PackPatch("rune.rzdiy-012.chaos-shop-restock", "谜之药剂", Hexes = [typeof(RzdiyHex012Rune)])]
	private static class ChaosShopRestockPatch
	{
		[HarmonyPostfix]
		private static void Postfix(MerchantPotionEntry __instance)
		{
			if (__instance.Player?.GetRelic<RzdiyHex012Rune>() == null)
			{
				return;
			}

			ReplaceWithChaosPotion(__instance);
		}
	}

	// 闪电战（Blitz）商店的「药剂」条目：原版当场构造 2 个随机 PotionReward 并 OfferCustom。
	[HarmonyPatch(typeof(BlitzMerchantPotionsEntry), "OnTrySelect")]
	[PackPatch("rune.rzdiy-012.chaos-blitz-potions", "谜之药剂", Hexes = [typeof(RzdiyHex012Rune)])]
	private static class ChaosBlitzPotionsPatch
	{
		[HarmonyPrefix]
		private static bool Prefix(BlitzMerchantPotionsEntry __instance, ref Task<bool> __result)
		{
			if (__instance.Player?.GetRelic<RzdiyHex012Rune>() == null)
			{
				return true;
			}

			__result = OfferChaosPotionsAsync(__instance.Player);
			return false;
		}

		private static async Task<bool> OfferChaosPotionsAsync(Player player)
		{
			List<Reward> rewards = [];
			await PlayerCmd.GainMaxPotionCount(1, player);
			for (int i = 0; i < 2; i++)
			{
				rewards.Add(new PotionReward(ModelDb.Potion<EntropicBrew>().ToMutable(), player).SetRng(player.PlayerRng.Shops));
			}

			await RewardsCmd.OfferCustom(player, rewards);
			return true;
		}
	}
}
