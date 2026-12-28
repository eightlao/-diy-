using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models.Events;

namespace HextechRunesrzdiy220;

/// <summary>「巨型产业」（通用）：商人会售卖先古遗物，价格 500～888，涅奥的先古遗物 100～250。</summary>
public sealed class RzdiyHex063Rune : PackHexRune
{
	private static HashSet<ModelId>? _neowRelics;

	// 涅奥事件可能给出的全部遗物，不只是名字带“涅奥”的几件。
	private static HashSet<ModelId> NeowRelics => _neowRelics ??= ModelDb.Event<Neow>().AllPossibleOptions
		.Select(static option => option.Relic?.Id)
		.OfType<ModelId>()
		.ToHashSet();

	// 先古遗物的原版价格是不可购买的天文数字。这里按幕次和遗物算出固定价格，重开界面不会变。
	public override decimal ModifyMerchantPrice(Player player, MerchantEntry entry, decimal cost)
	{
		if (player != Owner || entry is not MerchantRelicEntry { Model: { Rarity: RelicRarity.Ancient } relic })
		{
			return cost;
		}

		(int lowest, int highest) = NeowRelics.Contains(relic.Id) ? (100, 250) : (500, 888);
		return lowest + HextechStableRandom.IndexFromRawParts(
			highest - lowest + 1,
			player.RunState.Rng.StringSeed,
			"rdiy-hex063-price",
			player.RunState.CurrentActIndex.ToString(),
			HextechStableRandom.PlayerKey(player),
			relic.Id.Entry);
	}

	/// <summary>这名玩家现在能买的先古遗物，都已初始化完毕，可以直接上架。</summary>
	/// <remarks>用 IsAllowedAtNeow 而不是只看 IsAllowed：涅奥的「万花筒」「卷轴盒」把角色卡池/卡牌解锁条件写在 IsAllowedAtNeow 里，
	/// 未满足时买下会在发放阶段出错；涅奥的骨头不覆写该条件，未持有时照常进入货池，已持有时按所有遗物通用的“不重复上架”规则排除。</remarks>
	private static List<RelicModel> GetAncientRelicsForSale(Player player, IReadOnlySet<ModelId> onShelf)
	{
		RunState runState = (RunState)player.RunState;
		return ModelDb.AllRelics
			.Where(relic => relic.Rarity == RelicRarity.Ancient
				&& relic.IsAllowedInShops
				&& relic.IsAllowedAtNeow(player)
				&& !onShelf.Contains(relic.Id)
				&& player.Relics.All(owned => owned.Id != relic.Id))
			.OrderBy(static relic => relic.Id.Entry, StringComparer.Ordinal)
			.Select(static relic => relic.ToMutable())
			.Where(relic => AncientRelicSetup.TryPrepare(relic, player, runState))
			.ToList();
	}

	/// <summary>进货时把第一个遗物货位换成先古遗物，另外两个照原版。</summary>
	/// <remarks>
	/// 原版方法是私有静态方法，进货没有可用的 Hook；在后缀里替换货位，会让原版先从遗物池抽走一件再丢掉，影响之后的遗物，
	/// 因此只在持有者进货时跳过原版，并保持原版的稀有度抽取次序。
	/// </remarks>
	[HarmonyPatch(typeof(MerchantInventory), "GetDefaultRelicEntries", typeof(Player))]
	[PackPatch("rune.rzdiy-063.stock", "巨型产业", Hexes = [typeof(RzdiyHex063Rune)], CopiesVanillaLogic = true)]
	private static class StockPatch
	{
		[HarmonyPrefix]
		[HarmonyPriority(Priority.Low)]
		private static bool Prefix(Player player, ref List<MerchantRelicEntry> __result)
		{
			// 「会员卡」的特殊商店只卖商店遗物，先古遗物会被它滤掉，留下空货位。
			if (player.GetRelic<RzdiyHex063Rune>() == null
				|| RzdiyHex115Rune.IsInSpecialShop()
				|| GetAncientRelicsForSale(player, new HashSet<ModelId>()) is not { Count: > 0 } ancients)
			{
				return true;
			}

			RunState runState = (RunState)player.RunState;
			RelicModel ancient = ancients[HextechStableRandom.Index(
				runState,
				ancients.Count,
				"rdiy-hex063-shop-ancient",
				HextechStableRandom.PlayerKey(player),
				runState.CurrentActIndex.ToString())];

			// 原版会先抽好前两个货位的稀有度，第一次的结果这里用不到，但次数要一致。
			RelicFactory.RollRarity(player.PlayerRng.Shops);
			RelicRarity second = RelicFactory.RollRarity(player.PlayerRng.Shops);
			__result =
			[
				new MerchantRelicEntry(ancient, player),
				new MerchantRelicEntry(second, player),
				new MerchantRelicEntry(RelicRarity.Shop, player)
			];
			return false;
		}
	}

	/// <summary>买走先古遗物后补货（送货员等）时，补上另一件先古遗物；普通货位照原版补货。</summary>
	/// <remarks>原版在补货方法内部直接抽普通遗物，没有 Hook 能指定补什么，因此只对先古货位跳过原版。</remarks>
	[HarmonyPatch(typeof(MerchantRelicEntry), "RestockAfterPurchase", typeof(MerchantInventory))]
	[PackPatch("rune.rzdiy-063.restock", "巨型产业", Hexes = [typeof(RzdiyHex063Rune)])]
	private static class RestockPatch
	{
		[HarmonyPrefix]
		[HarmonyPriority(Priority.Low)]
		[HarmonyBefore(PackPatcher.HextechRunesHarmonyId)]
		private static bool Prefix(MerchantRelicEntry __instance, MerchantInventory? inventory)
		{
			Player player = __instance.Player;
			if (__instance.Model?.Rarity != RelicRarity.Ancient
				|| player.GetRelic<RzdiyHex063Rune>() == null
				|| VanillaMembers.SetMerchantRelic is not { } setRelic)
			{
				return true;
			}

			HashSet<ModelId> onShelf = inventory?.RelicEntries.Select(static entry => entry.Model?.Id).OfType<ModelId>().ToHashSet() ?? [];
			List<RelicModel> ancients = GetAncientRelicsForSale(player, onShelf);
			if (ancients.Count == 0)
			{
				return true;
			}

			RunState runState = (RunState)player.RunState;
			setRelic.Invoke(__instance, [ancients[HextechStableRandom.Index(
				runState,
				ancients.Count,
				"rdiy-hex063-restock",
				HextechStableRandom.PlayerKey(player),
				runState.CurrentActIndex.ToString(),
				runState.TotalFloor.ToString())]]);
			return false;
		}
	}
}
