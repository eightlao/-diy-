using Godot;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;

namespace HextechRunesrzdiy220;

/// <summary>特殊商店的货架：只留商店稀有度的遗物；115 的特殊商店判定优先于「巨型产业」（063）的先古保底。</summary>
public sealed partial class RzdiyHex115Rune
{
	private const int RelicSlots = 3;

	/// <summary>全队当前所在的房间是否是特殊商店。</summary>
	internal static bool IsInSpecialShop()
	{
		if (RunManager.Instance.DebugOnlyGetState() is not { CurrentMapCoord: { } coord } runState || !IsOwnedByAnyPlayer(runState))
		{
			return false;
		}

		return runState.Map.GetPoint(coord)?.Quests.Any(static quest => quest is RzdiyHex115Rune) == true
			|| GetOwnedRunes(runState).Any(rune => rune.SavedShopAct == runState.CurrentActIndex
				&& rune.SavedShopCol == coord.col
				&& rune.SavedShopRow == coord.row);
	}

	private static bool ShouldFilter(MerchantInventory inventory)
	{
		return inventory.Player.GetRelic<RzdiyHex115Rune>() != null && IsInSpecialShop();
	}

	private static void RemoveOtherGoods(MerchantInventory inventory)
	{
		(inventory.CharacterCardEntries as List<MerchantCardEntry>)?.Clear();
		(inventory.ColorlessCardEntries as List<MerchantCardEntry>)?.Clear();
		(inventory.PotionEntries as List<MerchantPotionEntry>)?.Clear();
		(inventory.RelicEntries as List<MerchantRelicEntry>)?.RemoveAll(static entry => entry.Model?.Rarity != RelicRarity.Shop);
		if (inventory.CardRemovalEntry != null)
		{
			VanillaMembers.SetCardRemovalEntry?.Invoke(inventory, [null]);
		}
	}

	/// <summary>把遗物补满三格。界面固定有三个遗物位，空着的位没有条目，会让商店界面报错、房间进不去。</summary>
	private static void FillRelicSlots(MerchantInventory inventory)
	{
		if (inventory.RelicEntries is not List<MerchantRelicEntry> entries)
		{
			return;
		}

		while (entries.Count < RelicSlots)
		{
			MerchantRelicEntry entry = new(RelicRarity.Shop, inventory.Player);
			if (entry.Model is not { Rarity: RelicRarity.Shop })
			{
				// 本局的商店遗物已经抽完，改从全部商店遗物里补，优先选货架上没有的。
				List<RelicModel> shopRelics = ModelDb.AllRelics
					.Where(static relic => relic.Rarity == RelicRarity.Shop && relic.IsAllowedInShops)
					.OrderBy(static relic => relic.Id.Entry, StringComparer.Ordinal)
					.ToList();
				RelicModel? substitute = shopRelics.FirstOrDefault(relic => entries.All(existing => existing.Model?.Id != relic.Id))
					?? shopRelics.FirstOrDefault();
				if (substitute == null)
				{
					return;
				}

				entry = new MerchantRelicEntry(substitute.ToMutable(), inventory.Player);
			}

			entries.Add(entry);
		}
	}

	/// <summary>在条目编号之前清理货架。每一端都为每名玩家执行，编号因此保持一致。</summary>
	[HarmonyPatch(typeof(MerchantInventory), nameof(MerchantInventory.Setup))]
	[PackPatch("rune.rzdiy-115.shop-setup", "会员卡", Hexes = [typeof(RzdiyHex115Rune)])]
	private static class InventorySetupPatch
	{
		[HarmonyPrefix]
		private static void Prefix(MerchantInventory __instance)
		{
			if (ShouldFilter(__instance))
			{
				RemoveOtherGoods(__instance);
				FillRelicSlots(__instance);
			}
		}
	}

	/// <summary>本体等模组会在建好货架之后再加商品（例如随机锻造器），进店时再清一次。</summary>
	[HarmonyPatch(typeof(MerchantSynchronizer), nameof(MerchantSynchronizer.OnMerchantEntered))]
	[PackPatch("rune.rzdiy-115.shop-entered", "会员卡", Hexes = [typeof(RzdiyHex115Rune)])]
	private static class MerchantEnteredPatch
	{
		[HarmonyPostfix]
		private static void Postfix(MerchantSynchronizer __instance)
		{
			if (RunManager.Instance.DebugOnlyGetState() is not { } runState)
			{
				return;
			}

			foreach (Player player in runState.Players)
			{
				MerchantInventory inventory = __instance.GetInventoryFor(player);
				if (ShouldFilter(inventory))
				{
					RemoveOtherGoods(inventory);
					// 会员卡优先：进店二次清理后同样补齐三格，防止 063 先古/本体随机锻造器等晚段条目被移除后只剩两格。
					FillRelicSlots(inventory);
				}
			}
		}
	}

	/// <summary>特殊商店里的遗物，包括买走后补的货，都按商店稀有度抽取。</summary>
	[HarmonyPatch(typeof(MerchantRelicEntry), "FillSlot", typeof(RelicRarity), typeof(IEnumerable<RelicModel>))]
	[PackPatch("rune.rzdiy-115.shop-restock", "会员卡", Hexes = [typeof(RzdiyHex115Rune)])]
	private static class RestockRarityPatch
	{
		[HarmonyPrefix]
		private static void Prefix(ref RelicRarity rarity)
		{
			if (rarity != RelicRarity.Shop && IsInSpecialShop())
			{
				rarity = RelicRarity.Shop;
			}
		}
	}

	/// <summary>
	/// 原版设置手柄焦点时会访问每个货位的条目，包括已经隐藏的货架。清空货架后先移除这些空货位，否则界面报错、房间进不去。
	/// </summary>
	[HarmonyPatch(typeof(NMerchantInventory), "UpdateNavigation")]
	[PackPatch("rune.rzdiy-115.shop-navigation", "会员卡", Hexes = [typeof(RzdiyHex115Rune)])]
	private static class EmptySlotPatch
	{
		[HarmonyPrefix]
		private static void Prefix(NMerchantInventory __instance)
		{
			if (__instance.Inventory == null || !IsInSpecialShop())
			{
				return;
			}

			foreach (FieldInfo? field in VanillaMembers.ShopSlotContainers)
			{
				if (field?.GetValue(__instance) is not Control container)
				{
					continue;
				}

				foreach (NMerchantSlot slot in container.GetChildren().OfType<NMerchantSlot>().Where(static slot => slot.Entry == null).ToArray())
				{
					container.RemoveChild(slot);
					slot.QueueFree();
				}
			}

			if (VanillaMembers.ShopCardRemovalNode?.GetValue(__instance) is NMerchantCardRemoval { Entry: null } removal)
			{
				removal.Visible = false;
				VanillaMembers.ShopCardRemovalNode.SetValue(__instance, null);
			}
		}
	}
}
