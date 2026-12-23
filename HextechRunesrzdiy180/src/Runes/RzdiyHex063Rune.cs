using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models.Events;

namespace HextechRunesrzdiy180;

/// <summary>现在商人会售卖先古遗物(价格500～999不等，涅奥的100～250)</summary>
public sealed partial class RzdiyHex063Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	private static HashSet<string>? _neowRelicIds;

	// “涅奥的”遗物 = 涅奥事件所有可能给出的遗物（即 NeowsBones 所说的“涅奥遗物”），不只是 4 件名字带“涅奥的”的遗物。
	private static HashSet<string> NeowRelicIds
	{
		get
		{
			if (_neowRelicIds != null)
			{
				return _neowRelicIds;
			}

			HashSet<string> ids = ModelDb.Event<Neow>()
				.AllPossibleOptions
				.Select(static option => option.Relic)
				.OfType<RelicModel>()
				.Select(static relic => relic.Id.Entry)
				.ToHashSet(StringComparer.Ordinal);
			return _neowRelicIds = ids;
		}
	}

	private static bool IsNeowRelic(RelicModel relic)
	{
		return NeowRelicIds.Contains(relic.Id.Entry);
	}

	// 先古遗物原版 MerchantCost 为 999999999（不卖）。这里给持有者商店里的先古遗物定价：
	// 普通先古 500~999，涅奥事件的那批先古遗物（NeowRelicIds）100~250；按模型与幕确定性定价，UI 重绘不跳价。
	public override decimal ModifyMerchantPrice(Player player, MerchantEntry entry, decimal cost)
	{
		if (player != Owner || entry is not MerchantRelicEntry relicEntry || relicEntry.Model is not { } relic || relic.Rarity != RelicRarity.Ancient)
		{
			return cost;
		}

		RunState runState = (RunState)player.RunState;
		bool neow = IsNeowRelic(relic);
		int low = neow ? 100 : 500;
		int span = neow ? 151 : 500;
		int roll = HextechStableRandom.IndexFromRawParts(
			span,
			runState.Rng.StringSeed,
			"rdiy-hex063-price",
			runState.CurrentActIndex.ToString(),
			HextechStableRandom.PlayerKey(player),
			relic.Id.Entry);
		return low + roll;
	}

	// 原版 GetDefaultRelicEntries 私有静态：普通商店创建时用它生成 3 个遗物货位。
	// 持有本符文时保留原版 2 个普通/商店货位，只把第 1 个随机位换成先古遗物（不是整店只卖先古）。
	[PackPatch("rzdiy-hex063.ancient-shop", "巨型产业", Hexes = [typeof(RzdiyHex063Rune)])]
	[HarmonyPatch(typeof(MerchantInventory), "GetDefaultRelicEntries", typeof(Player))]
	private static class RzdiyHex063AncientShopPatch
	{
		[HarmonyPrefix]
		private static bool Prefix(Player player, ref List<MerchantRelicEntry> __result)
		{
			if (player.GetRelic<RzdiyHex063Rune>() == null)
			{
				return true;
			}

			// 与 115 会员卡的特殊商店冲突：115 要求只售 Shop 稀有度。若这里塞入 1 个先古位，
			// 115 的 FilterSpecialShopInventory 会把它滤掉，剩余 2 个货位 → NMerchantInventory 的
			// 第 3 个空 Relic 子节点 Entry=null，UpdateNavigation 空引用卡死。特殊商店让原版
			// GetDefaultRelicEntries 走（115 的 FillSlot 前缀会把 3 格都强制为 Shop 稀有度）。
			if (RzdiyHex115Rune.IsSpecialShopActive())
			{
				return true;
			}

			__result = BuildMixedShopRelicEntries(player);
			return false;
		}
	}

	// 原版补货（TheCourier 等）走 MerchantRelicEntry.RestockAfterPurchase → FillSlot 的普通稀有度池；
	// 持有本符文时只有“买走的是先古遗物”这一份才从先古池补回先古位（排除当前货架和已持有的）；
	// 普通位补货保持原版随机稀有度混池，保证商店不是只剩先古遗物。
	[PackPatch("rzdiy-hex063.ancient-shop-restock", "巨型产业", Hexes = [typeof(RzdiyHex063Rune)])]
	[HarmonyPatch(typeof(MerchantRelicEntry), "RestockAfterPurchase", typeof(MerchantInventory))]
	private static class RzdiyHex063AncientRestockPatch
	{
		[HarmonyPrefix]
		private static bool Prefix(MerchantRelicEntry __instance, MerchantInventory? inventory)
		{
			Player player = __instance.Player;
			if (player.GetRelic<RzdiyHex063Rune>() == null
				|| __instance.Model?.Rarity != RelicRarity.Ancient)
			{
				return true;
			}

			RunState runState = (RunState)player.RunState;
			HashSet<string> excluded = inventory == null
				? new HashSet<string>(StringComparer.Ordinal)
				: inventory.RelicEntries
					.Select(static entry => entry.Model)
					.OfType<RelicModel>()
					.Select(static relic => relic.Id.Entry)
					.ToHashSet(StringComparer.Ordinal);
			List<RelicModel> pool = BuildAncientShopPool(player, runState, excluded);
			if (pool.Count == 0)
			{
				return true;
			}

			int index = HextechStableRandom.Index(
				runState,
				pool.Count,
				"rdiy-hex063-restock",
				HextechStableRandom.PlayerKey(player),
				runState.CurrentActIndex.ToString(),
				runState.TotalFloor.ToString());
			MethodInfo? setModel = typeof(MerchantRelicEntry).GetMethod("SetModel", BindingFlags.Instance | BindingFlags.NonPublic);
			if (setModel == null)
			{
				return true;
			}

			setModel.Invoke(__instance, [pool[index]]);
			return false;
		}
	}

	// 不再整店替换：保留原版 [随机稀有度, 随机稀有度, Shop专属] 三格，只把第 1 格换成随机先古遗物。
	// 这样商店既会卖先古遗物，也仍会卖原本的普通/商店遗物（用户：可以出售先古遗物而不是只有先古遗物）。
	private static List<MerchantRelicEntry> BuildMixedShopRelicEntries(Player player)
	{
		RunState runState = (RunState)player.RunState;
		List<RelicModel> pool = BuildAncientShopPool(player, runState, null);
		RelicModel? ancient = null;
		if (pool.Count > 0)
		{
			int index = HextechStableRandom.Index(
				runState,
				pool.Count,
				"rdiy-hex063-shop-ancient",
				HextechStableRandom.PlayerKey(player),
				runState.CurrentActIndex.ToString());
			ancient = pool[index];
		}

		RelicRarity[] rarities =
		[
			RelicFactory.RollRarity(player.PlayerRng.Shops),
			RelicFactory.RollRarity(player.PlayerRng.Shops),
			RelicRarity.Shop
		];
		List<MerchantRelicEntry> entries = new(rarities.Length);
		for (int i = 0; i < rarities.Length; i++)
		{
			entries.Add(i == 0 && ancient != null
				? new MerchantRelicEntry(ancient, player)
				: new MerchantRelicEntry(rarities[i], player));
		}
		return entries;
	}

	// 候选先古遗物池（mutable 实例）。ArchaicTooth / TouchOfOrobas 依赖玩家牌组前置：
	// 与 RelicBundleGrantHelper 同口径先调用 SetupForPlayer，返回 false 的候选剔除。
	private static List<RelicModel> BuildAncientShopPool(Player player, RunState runState, HashSet<string>? excludedIds)
	{
		List<RelicModel> pool = [];
		foreach (RelicModel canonical in ModelDb.AllRelics
			.Where(static relic => relic.Rarity == RelicRarity.Ancient && relic.IsAllowedInShops)
			.OrderBy(static relic => relic.Id.Entry, StringComparer.Ordinal))
		{
			if (!canonical.IsAllowed(runState)
				|| player.Relics.Any(owned => owned.Id == canonical.Id)
				|| (excludedIds != null && excludedIds.Contains(canonical.Id.Entry)))
			{
				continue;
			}

			RelicModel mutable = canonical.ToMutable();
			if (!RzdiyAncientRelicSupport.Prepare(mutable, player, runState))
			{
				continue;
			}

			pool.Add(mutable);
		}

		return pool;
	}
}
