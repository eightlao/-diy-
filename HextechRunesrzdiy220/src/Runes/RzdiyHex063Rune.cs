using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models.Events;

namespace HextechRunesrzdiy220;

/// <summary>「巨型产业」（通用）：商店三个遗物货位各自独立 1/3 概率成为先古遗物；若三格全部未中，再稳定随机强制 1 格保底，因此每店至少 1 个（可出 2～3 个）。先古遗物价格 500～888，涅奥的先古遗物 100～250。会员卡（115）特殊商店判定优先，先古保底不接管。</summary>
public sealed class RzdiyHex063Rune : PackHexRune
{
	// 原版商店固定三个遗物货位。每格独立 1/3 概率判定先古；三格全空时再均匀强制 1 格保底，
	// 因此每店至少 1 个、也可能出 2～3 个（先古池为空时才退回原版）。
	internal const int RelicSlotCount = 3;

	// 每格基础 1/3 独立判定；三格全空时再从三格中均匀强制 1 格保底（保底格仍各 1/3）。
	private const int AncientSlotChanceDenominator = 3;

	private static HashSet<ModelId>? _neowRelics;

	// 涅奥事件可能给出的全部遗物，不只是名字带“涅奥”的几件。
	private static HashSet<ModelId> NeowRelics => _neowRelics ??= ModelDb.Event<Neow>().AllPossibleOptions
		.Select(static option => option.Relic?.Id)
		.OfType<ModelId>()
		.ToHashSet();

	// 先古遗物的原版价格是不可购买的天文数字。这里按幕次和遗物算出固定基准价，重开界面不会变。
	// 会员卡（115）特殊商店优先，不在这里改写价格；若会员卡/信使等折扣在 063 之前已经生效，
	// 按原版 _cost 与当前 cost 的比例保留折扣，避免获得顺序吞掉折扣；之后的折扣仍由原版继续作用。
	public override decimal ModifyMerchantPrice(Player player, MerchantEntry entry, decimal cost)
	{
		if (player != Owner
			|| RzdiyHex115Rune.IsInSpecialShop()
			|| entry is not MerchantRelicEntry { Model: { Rarity: RelicRarity.Ancient } relic })
		{
			return cost;
		}

		(int lowest, int highest) = NeowRelics.Contains(relic.Id) ? (100, 250) : (500, 888);
		int basePrice = lowest + HextechStableRandom.IndexFromRawParts(
			highest - lowest + 1,
			player.RunState.Rng.StringSeed,
			"rdiy-hex063-price",
			player.RunState.CurrentActIndex.ToString(),
			HextechStableRandom.PlayerKey(player),
			relic.Id.Entry);
		int rawCost = VanillaMembers.MerchantEntryCost?.GetValue(entry) is int raw ? raw : 0;
		return ApplyPriorMerchantModifiers(basePrice, cost, rawCost);
	}

	/// <summary>先古基准价固定后，保留 063 之前已经生效的折扣（会员卡/信使等）；063 之后的折扣仍由原版继续计算。</summary>
	/// <remarks>原版会员卡（商店 50% 折扣）与信使（20%）都是乘法折扣，但它们在遗物监听列表中的位置取决于获得顺序。
	/// 如果先于 063 执行，固定价会吞掉已打折的 cost；这里用当前 cost 相对原版 _cost 的比例还原，再乘到先古基准价上。
	/// 063 之后的折扣继续由原版 Hook 作用于返回值，因此无论获得顺序，最终折扣一致。</remarks>
	internal static decimal ApplyPriorMerchantModifiers(int basePrice, decimal currentCost, int rawCost)
	{
		if (basePrice <= 0 || rawCost <= 0 || currentCost < 0)
		{
			return basePrice;
		}

		return currentCost == rawCost ? basePrice : basePrice * (currentCost / rawCost);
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

	/// <summary>三格独立 1/3 全部未中时，用稳定随机在三个货位中等概率选出一个保底先古位（0/1/2 各 1/3）；不消耗共享 RNG，重开商店界面结果不变。</summary>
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

	/// <summary>把选中的保底先古位转换为三格掩码：恒有且仅有 1 个 true（用于三格全空时的保底）。</summary>
	internal static bool[] BuildAncientSlotMask(int selectedSlot)
	{
		bool[] mask = new bool[RelicSlotCount];
		if (selectedSlot >= 0 && selectedSlot < RelicSlotCount)
		{
			mask[selectedSlot] = true;
		}

		return mask;
	}

	/// <summary>单个遗物栏的基础先古判定：独立 1/3（稳定随机取模 3 == 0），不消耗共享 RNG。</summary>
	internal static bool RollAncientSlot(string seed, string playerKey, int actIndex, int totalFloor, int slotIndex)
	{
		return HextechStableRandom.IndexFromRawParts(
			AncientSlotChanceDenominator,
			"rdiy-hex063-stock-roll",
			seed,
			playerKey,
			actIndex.ToString(),
			totalFloor.ToString(),
			slotIndex.ToString()) == 0;
	}

	/// <summary>初始进货三格掩码：每格独立 1/3 判定；若三格全空，则等概率强制 1 格保底。因此恒有至少 1 个、最多 3 个先古货位。</summary>
	internal static bool[] BuildStockAncientSlotMask(string seed, string playerKey, int actIndex, int totalFloor)
	{
		bool[] mask = new bool[RelicSlotCount];
		for (int slot = 0; slot < mask.Length; slot++)
		{
			mask[slot] = RollAncientSlot(seed, playerKey, actIndex, totalFloor, slot);
		}

		if (!mask.Any(static selected => selected))
		{
			return BuildAncientSlotMask(PickAncientSlotIndex(seed, playerKey, actIndex, totalFloor));
		}

		return mask;
	}

	/// <summary>会员卡（115）特殊商店的判定优先于巨型产业：只要在 115 特殊商店，063 不接管货架；保证 115 只卖商店遗物的规则不被先古保底覆盖。</summary>
	internal static bool ShouldApplyGiantIndustryStock(bool ownsGiantIndustry, bool isMemberCardSpecialShop)
	{
		return !isMemberCardSpecialShop && ownsGiantIndustry;
	}

	/// <summary>补货接管条件：会员卡 115 特殊商店优先；普通商店持有 063 且不是 hextech 托管条目时接管，逐格 1/3 判定并在无先古时保底。</summary>
	internal static bool ShouldApplyGiantIndustryRestock(bool ownsGiantIndustry, bool isMemberCardSpecialShop, bool isHextechManaged)
	{
		return !isMemberCardSpecialShop && ownsGiantIndustry && !isHextechManaged;
	}

	/// <summary>补货格是否补成先古：基础 1/3 命中即补；若货架其余格已无先古，则强制补 1 个保底。先古池为空时由调用方退回原版。</summary>
	internal static bool ShouldRestockAncientSlot(bool rollHit, int otherAncientsOnShelf)
	{
		return rollHit || otherAncientsOnShelf <= 0;
	}

	/// <summary>单个补货格的基础先古判定：独立 1/3（稳定随机取模 3 == 0），不消耗共享 RNG；盐含货位、购买计数与金币，同格多次补货不重复。</summary>
	internal static bool RollRestockAncient(string seed, string playerKey, int actIndex, int totalFloor, string slotKey, int boughtRelics, int gold)
	{
		return HextechStableRandom.IndexFromRawParts(
			AncientSlotChanceDenominator,
			"rdiy-hex063-restock-roll",
			seed,
			playerKey,
			actIndex.ToString(),
			totalFloor.ToString(),
			slotKey,
			boughtRelics.ToString(),
			gold.ToString()) == 0;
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

	/// <summary>初始进货时三个遗物货位各自独立 1/3 概率成为先古遗物；若三格全部未中，再均匀强制 1 格保底，因此每店至少 1 个（允许 2～3 个），其余货位照原版稀有度与遗物池生成。</summary>
	/// <remarks>
	/// 原版方法是私有静态方法，进货没有可用的 Hook；在后缀里替换货位，会让原版先从遗物池抽走一件再丢掉，影响之后的遗物，
	/// 因此只在至少一格选中先古且先古池有货时跳过原版，并完整保持原版的稀有度与定价 RNG 次数。
	/// 逐格 1/3 判定、全空保底选位与先古挑选都用稳定随机，不消耗商店 RNG；先古池为空（已持有/不可用）时整店退回原版普通货位。
	/// 多格先古通过 onShelf 排除重复；先古池不足时，后续命中格退回原版普通货位，仍保证已选中的先古至少 1 个。
	/// </remarks>
	[HarmonyPatch(typeof(MerchantInventory), "GetDefaultRelicEntries", typeof(Player))]
	[PackPatch("rune.rzdiy-063.stock", "巨型产业", Hexes = [typeof(RzdiyHex063Rune)], CopiesVanillaLogic = true)]
	private static class StockPatch
	{
		[HarmonyPrefix]
		[HarmonyPriority(Priority.Low)]
		private static bool Prefix(Player player, ref List<MerchantRelicEntry> __result)
		{
			// 会员卡（115）特殊商店的判定优先：115 只卖商店遗物，063 的保底不接管。
			bool isMemberCardSpecialShop = RzdiyHex115Rune.IsInSpecialShop();
			if (!ShouldApplyGiantIndustryStock(player.GetRelic<RzdiyHex063Rune>() != null, isMemberCardSpecialShop))
			{
				return true;
			}

			RunState runState = (RunState)player.RunState;
			string playerKey = HextechStableRandom.PlayerKey(player);
			string act = runState.CurrentActIndex.ToString();
			string floor = runState.TotalFloor.ToString();
			// 三个货位各自独立 1/3 判定先古；三格全空时均匀强制 1 格保底，保证每店至少一个先古（可出 2～3 个）。
			bool[] ancientSlots = BuildStockAncientSlotMask(runState.Rng.StringSeed, playerKey, runState.CurrentActIndex, runState.TotalFloor);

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

	/// <summary>买走遗物后的补货：该格独立 1/3 概率补成先古；若货架其余格已无先古，则强制补 1 个保底，使补货后仍至少保有 1 个先古（也允许补出第 2～3 个）。</summary>
	/// <remarks>
	/// 原版在补货方法内部直接抽普通遗物，没有 Hook 能指定补什么，因此在本格命中先古或需要保底且先古池有货时跳过原版；
	/// 先古补货前仍按原版调用一次 RollRarity，随后经 VanillaMembers.SetMerchantRelic 写入先古条目（内部 CalcCost 消耗一次定价随机数）；
	/// 总 RNG 消耗与原版 RollRarity + FillSlot 一致。随机锻造器条目由本体补丁负责保持常驻，本补丁在它之前运行并对其放行。
	/// 会员卡（115）特殊商店内一律不接管，由 115 的 FillSlot 强制商店稀有度。
	/// 逐格 1/3 判定用稳定随机，盐里带玩家、幕、楼层、货位、购买计数与金币，同格多次补货不会重复同一判定；不消耗共享 RNG。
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
			// 会员卡（115）特殊商店的判定优先：特殊商店的补货全部交给 115 的 FillSlot 强制商店稀有度。
			bool isMemberCardSpecialShop = RzdiyHex115Rune.IsInSpecialShop();
			if (!ShouldApplyGiantIndustryRestock(
					player.GetRelic<RzdiyHex063Rune>() != null,
					isMemberCardSpecialShop,
					IsHextechManagedEntry(__instance.Model))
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
			int otherAncients = inventory?.RelicEntries.Count(entry => !ReferenceEquals(entry, __instance) && entry.Model?.Rarity == RelicRarity.Ancient) ?? 0;
			bool rollHit = RollRestockAncient(runState.Rng.StringSeed, playerKey, runState.CurrentActIndex, runState.TotalFloor, slotKey, boughtRelics, player.Gold);
			if (!ShouldRestockAncientSlot(rollHit, otherAncients))
			{
				// 本格未命中且货架其他格仍有先古：照原版补普通，仍保证至少 1 个先古。
				return true;
			}

			List<RelicModel> ancients = GetAncientRelicsForSale(player, onShelf);
			if (ancients.Count == 0)
			{
				// 先古池为空：退回原版补货（无法凭空补先古）。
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
