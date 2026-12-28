using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models.Events;

namespace HextechRunesrzdiy220;

/// <summary>「巨型产业」（通用）：商店的每个遗物货位生成时各有 1/3 概率是随机先古遗物；先古遗物价格 500～888，涅奥的先古遗物 100～250。</summary>
public sealed class RzdiyHex063Rune : PackHexRune
{
	// 原版商店固定三个遗物货位，初始进货与补货共用同一套逐格判定。
	private const int RelicSlotCount = 3;

	// 每格成为先古遗物的概率为 1/3（稳定随机取 3 个下标中的 0）；三格期望 3 × 1/3 = 1 件，与旧版固定一格必出持平。
	private const int AncientSlotChanceDenominator = 3;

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

	/// <summary>一个遗物货位本次生成是否判定为先古遗物。用稳定随机，不消耗任何共享 RNG。</summary>
	private static bool RollsAncientSlot(RunState runState, params string?[] saltParts)
	{
		return HextechStableRandom.Index(runState, AncientSlotChanceDenominator, saltParts) == 0;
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

	/// <summary>初始进货时三个遗物货位各自独立按 1/3 概率成为先古遗物，普通货位照原版稀有度与遗物池生成。</summary>
	/// <remarks>
	/// 原版方法是私有静态方法，进货没有可用的 Hook；在后缀里替换货位，会让原版先从遗物池抽走一件再丢掉，影响之后的遗物，
	/// 因此只在确实有一格要改成先古时跳过原版，并完整保持原版的稀有度与定价 RNG 次数。
	/// 货位判定与先古挑选都用稳定随机，不消耗商店 RNG；同店多格先古通过把已选遗物加入 onShelf 排除重复。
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
			bool[] ancientSlots = new bool[RelicSlotCount];
			for (int slot = 0; slot < ancientSlots.Length; slot++)
			{
				ancientSlots[slot] = RollsAncientSlot(
					runState,
					"rdiy-hex063-stock-roll",
					playerKey,
					act,
					floor,
					slot.ToString());
			}

			if (!ancientSlots.Any(static selected => selected))
			{
				return true;
			}

			// 先把要上架的先古遗物全部选好，再碰原版 RNG；已选中的先古放进 onShelf，保证同店不重复。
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
				// 三格先古池都为空：原版照常生成三个普通货位。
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

	/// <summary>买走任意遗物后的补货也逐格独立按 1/3 概率重新判定是否补成先古遗物，不再“先古补先古”；普通结果照原版补货。</summary>
	/// <remarks>
	/// 原版在补货方法内部直接抽普通遗物，没有 Hook 能指定补什么，因此只在本次判定为先古且池中有货时跳过原版；
	/// 跳过前仍按原版调用一次 RollRarity，随后经 VanillaMembers.SetMerchantRelic 写入先古条目（内部 CalcCost 消耗一次定价随机数），
	/// 总 RNG 消耗与原版 RollRarity + FillSlot 一致。随机锻造器条目由本体补丁负责保持常驻，本补丁在它之前运行并对其放行。
	/// 补货判定与先古挑选都用稳定随机，盐里带玩家、幕、楼层、货位、购买计数与金币，同格多次补货不会重复同一判定。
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

			if (!RollsAncientSlot(
				runState,
				"rdiy-hex063-restock-roll",
				playerKey,
				act,
				floor,
				slotKey,
				boughtRelics.ToString(),
				player.Gold.ToString()))
			{
				return true;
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
