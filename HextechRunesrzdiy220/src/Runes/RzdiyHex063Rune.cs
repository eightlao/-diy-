using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models.Events;

namespace HextechRunesrzdiy220;

/// <summary>「巨型产业」（通用）：商店三个遗物货位各有均等 1/3 概率成为先古遗物，且每店必有 1 个先古遗物；先古遗物价格 500～888，涅奥的先古遗物 100～250。</summary>
public sealed class RzdiyHex063Rune : PackHexRune
{
	// 原版商店固定三个遗物货位。每个商店先在三个货位中等概率选出一个先古货位（每格 1/3），
	// 其余两格照原版稀有度生成；因此每个商店恰好有一个先古货位（先古池为空时才退回原版）。
	internal const int RelicSlotCount = 3;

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

	/// <summary>按稳定随机在三个遗物货位中等概率选出一个先古货位（0/1/2 各 1/3）；不消耗共享 RNG，重开商店界面结果不变。</summary>
	internal static int PickAncientSlotIndex(string seed, string playerKey, int actIndex, int totalFloor)
	{
		return HextechStableRandom.IndexFromRawParts(
			RelicSlotCount,
			"rdiy-hex063-ancient-slot",
			seed,
			playerKey,
			actIndex.ToString(),
			totalFloor.ToString());
	}

	/// <summary>把选中的先古货位转换为三格掩码：恒有且仅有 1 个 true，保证每店至少（且恰好）1 个先古遗物。</summary>
	internal static bool[] BuildAncientSlotMask(int selectedSlot)
	{
		bool[] mask = new bool[RelicSlotCount];
		if (selectedSlot >= 0 && selectedSlot < RelicSlotCount)
		{
			mask[selectedSlot] = true;
		}

		return mask;
	}

	/// <summary>补货规则：只有买走的先古货位继续补先古；普通货位照原版补普通，避免出现第 2 个先古或把唯一的先古补丢。</summary>
	internal static bool ShouldRestockAncient(RelicRarity? purchasedRarity)
	{
		return purchasedRarity == RelicRarity.Ancient;
	}

	/// <summary>该货位在货架上的下标（初始进货与补货都靠它区分同店同层的不同货位）；找不到时退回条目编号。</summary>
	private static string GetRelicSlotKey(MerchantRelicEntry entry, MerchantInventory? inventory)
	{
		if (inventory?.RelicEntries is { } entries)
		{
			for (int i = 0; i < entries.Count; i++)
			{
				if (ReferenceEquals(entries[i], entry))
				{
					return i.ToString();
				}
			}
		}

		return entry.Id?.ToString() ?? "none";
	}

	/// <summary>随机锻造器货位等由本体海克斯注册表管理的条目，不归本补丁补货。</summary>
	private static bool IsHextechManagedEntry(RelicModel? relic)
	{
		return relic is RandomForgeShopRelic
			|| relic is HextechRelicBase
			|| HextechRunesApi.IsHextechRelic(relic)
			|| HextechInternals.IsHextechManagedRelic?.Invoke(relic) == true;
	}

	/// <summary>初始进货时三个遗物货位各有均等 1/3 概率成为先古遗物：稳定随机选出一个先古货位，保证每店恰好 1 个先古遗物，其余货位照原版稀有度与遗物池生成。</summary>
	/// <remarks>
	/// 原版方法是私有静态方法，进货没有可用的 Hook；在后缀里替换货位，会让原版先从遗物池抽走一件再丢掉，影响之后的遗物，
	/// 因此只在选中先古货位且先古池有货时跳过原版，并完整保持原版的稀有度与定价 RNG 次数。
	/// 先古货位与先古挑选都用稳定随机，不消耗商店 RNG；先古池为空（已持有/不可用）时整店退回原版普通货位。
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
				|| RzdiyHex115Rune.IsInSpecialShop())
			{
				return true;
			}

			RunState runState = (RunState)player.RunState;
			string playerKey = HextechStableRandom.PlayerKey(player);
			string act = runState.CurrentActIndex.ToString();
			string floor = runState.TotalFloor.ToString();
			// 三个货位等概率选一个先古位（每格 1/3）；掩码恒为恰好一个 true，保证每店至少一个先古。
			int ancientSlot = PickAncientSlotIndex(runState.Rng.StringSeed, playerKey, runState.CurrentActIndex, runState.TotalFloor);
			bool[] ancientSlots = BuildAncientSlotMask(ancientSlot);

			if (!ancientSlots.Any(static selected => selected))
			{
				return true;
			}

			// 先把要上架的先古遗物选好，再碰原版 RNG；先古池为空时回退原版普通货位（无法保证先古）。
			RelicModel?[] picks = new RelicModel?[RelicSlotCount];
			HashSet<ModelId> onShelf = new();
			for (int slot = 0; slot < ancientSlots.Length; slot++)
			{
				if (!ancientSlots[slot])
				{
					continue;
				}

				List<RelicModel> ancients = GetAncientRelicsForSale(player, onShelf);
				if (ancients.Count == 0)
				{
					continue;
				}

				RelicModel ancient = ancients[HextechStableRandom.Index(
					runState,
					ancients.Count,
					"rdiy-hex063-stock-ancient",
					playerKey,
					act,
					floor,
					slot.ToString())];
				picks[slot] = ancient;
				onShelf.Add(ancient.Id);
			}

			if (picks.All(static pick => pick == null))
			{
				// 先古池为空：原版照常生成三个普通货位。
				return true;
			}

			// 从这里开始接管：原版先抽两次稀有度、第三格固定 Shop；随后每格构造（含先古）各消耗一次定价随机数。
			RelicRarity[] rarities =
			[
				RelicFactory.RollRarity(player.PlayerRng.Shops),
				RelicFactory.RollRarity(player.PlayerRng.Shops),
				RelicRarity.Shop
			];
			List<MerchantRelicEntry> entries = new(rarities.Length);
			for (int slot = 0; slot < rarities.Length; slot++)
			{
				if (picks[slot] is { } ancient)
				{
					entries.Add(new MerchantRelicEntry(ancient, player));
				}
				else
				{
					entries.Add(new MerchantRelicEntry(rarities[slot], player));
				}
			}

			__result = entries;
			return false;
		}
	}

	/// <summary>买走先古货位后的补货继续从先古池补先古；普通货位照原版补普通，保证补货后商店仍至少保有 1 个先古遗物。</summary>
	/// <remarks>
	/// 原版在补货方法内部直接抽普通遗物，没有 Hook 能指定补什么，因此只在买走的是先古遗物（且池中有货）时跳过原版；
	/// 普通货位不干预，避免补出第二个先古或把唯一先古补丢。先古补货前仍按原版调用一次 RollRarity，
	/// 随后经 VanillaMembers.SetMerchantRelic 写入先古条目（内部 CalcCost 消耗一次定价随机数）；
	/// 总 RNG 消耗与原版 RollRarity + FillSlot 一致。随机锻造器条目由本体补丁负责保持常驻，本补丁在它之前运行并对其放行。
	/// 先古挑选用稳定随机，盐里带玩家、幕、楼层、货位、购买计数与金币，同格多次补货不会重复同一判定。
	/// </remarks>
	[HarmonyPatch(typeof(MerchantRelicEntry), "RestockAfterPurchase", typeof(MerchantInventory))]
	[PackPatch("rune.rzdiy-063.restock", "巨型产业", Hexes = [typeof(RzdiyHex063Rune)], CopiesVanillaLogic = true)]
	private static class RestockPatch
	{
		[HarmonyPrefix]
		[HarmonyPriority(Priority.Low)]
		[HarmonyBefore(PackPatcher.HextechRunesHarmonyId)]
		private static bool Prefix(MerchantRelicEntry __instance, MerchantInventory? inventory)
		{
			Player player = __instance.Player;
			if (player.GetRelic<RzdiyHex063Rune>() == null
				|| RzdiyHex115Rune.IsInSpecialShop()
				|| IsHextechManagedEntry(__instance.Model)
				|| !ShouldRestockAncient(__instance.Model?.Rarity)
				|| VanillaMembers.SetMerchantRelic is not { } setRelic)
			{
				return true;
			}

			RunState runState = (RunState)player.RunState;
			string playerKey = HextechStableRandom.PlayerKey(player);
			string act = runState.CurrentActIndex.ToString();
			string floor = runState.TotalFloor.ToString();
			string slotKey = GetRelicSlotKey(__instance, inventory);
			int boughtRelics = 0;
			if (player.RunState.CurrentMapPointHistoryEntry is { } history)
			{
				boughtRelics = history.GetEntry(player.NetId).BoughtRelics.Count;
			}

			// 补货后的货架：被买走的条目马上会被替换，不算在架；其余条目（含随机锻造器）保留并排除重复。
			HashSet<ModelId> onShelf = inventory?.RelicEntries
				.Where(entry => !ReferenceEquals(entry, __instance))
				.Select(static entry => entry.Model?.Id)
				.OfType<ModelId>()
				.ToHashSet() ?? [];
			List<RelicModel> ancients = GetAncientRelicsForSale(player, onShelf);
			if (ancients.Count == 0)
			{
				return true;
			}

			RelicModel ancient = ancients[HextechStableRandom.Index(
				runState,
				ancients.Count,
				"rdiy-hex063-restock-ancient",
				playerKey,
				act,
				floor,
				slotKey,
				boughtRelics.ToString(),
				player.Gold.ToString())];

			// 原版 RestockAfterPurchase 会先 RollRarity 再 FillSlot；这里照抽一次，再由 SetModel/CalcCost 消耗定价随机数。
			RelicFactory.RollRarity(player.PlayerRng.Shops);
			setRelic.Invoke(__instance, [ancient]);
			return false;
		}
	}
}
