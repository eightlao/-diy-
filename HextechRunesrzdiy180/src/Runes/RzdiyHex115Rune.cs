using Godot;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.Core.Saves;

namespace HextechRunesrzdiy180;

/// <summary>每章额外增加一个特殊的商店节点，里面只会售卖商店遗物</summary>
public sealed partial class RzdiyHex115Rune : RzdiyHexBatchRune
{
	// 特殊商店的坐标（Quest 标记不进 SerializableMapPoint，读档后要按坐标把它加回地图节点）。
	private int _savedShopAct = -1;
	private int _savedShopCol = -1;
	private int _savedShopRow = -1;

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedShopAct
	{
		get => _savedShopAct;
		set => _savedShopAct = value;
	}

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedShopCol
	{
		get => _savedShopCol;
		set => _savedShopCol = value;
	}

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedShopRow
	{
		get => _savedShopRow;
		set => _savedShopRow = value;
	}

	protected override bool IsRoleAllowed(Player player) => true;

	// 会员卡可能在任意本幕获取（选海克斯奖励、事件、GM 等）。原来只在“仍处出生点”时同 seed 重生地图，
	// 中后期拿到 115 时地图早已生成完，特殊商店永远不会出现。现在获取后直接把当前地图包一层、Boss 前追加节点，
	// 再通知地图界面重建（InvokeMapChanged）。出生点的旧重生成路径仍保留：若拿到时地图尚不可用，MapRefresh 仍会兜底。
	public override async Task AfterObtained()
	{
		try
		{
			if (Owner?.RunState is not RunState runState
				|| runState.Map is RzdiyExtraShopActMap
				|| runState.Map is not (StandardActMap or HextechNodeActMap or SpoilsActMap or SavedActMap))
			{
				return;
			}

			if (TryAppendSpecialShopToCurrentMap(runState, runState.CurrentActIndex))
			{
				AbstractRoom? preFinished = runState.CurrentRoom is EventRoom { IsPreFinished: true } ? runState.CurrentRoom : null;
				await SaveManager.Instance.SaveRun(preFinished, saveProgress: false);
			}
		}
		catch (Exception ex)
		{
			PackLog.Warn("Rzdiy115", $"AfterObtained map append failed: {ex.GetType().Name}: {ex.Message}");
		}
	}

	// 把当前 ActMap（已含已访问节点/已改的类型）复制为 RzdiyExtraShopActMap，再在 Boss 前插入特殊商店节点。
	// 只改当前 runState 的内存地图；调用方负责存档/重绘（InvokeMapChanged）。
	private static bool TryAppendSpecialShopToCurrentMap(RunState runState, int actIndex)
	{
		if (runState.Map is RzdiyExtraShopActMap)
		{
			return false;
		}

		if (runState.Map is not (StandardActMap or HextechNodeActMap or SpoilsActMap or SavedActMap))
		{
			return false;
		}

		RzdiyHex115Rune? marker = null;
		foreach (Player player in runState.Players)
		{
			marker = player.GetRelic<RzdiyHex115Rune>();
			if (marker != null)
			{
				break;
			}
		}

		if (marker == null || runState.Map.GetAllMapPoints().Any(static p => p.Quests.Any(static q => q is RzdiyHex115Rune)))
		{
			return false;
		}

		RzdiyExtraShopActMap wrapper = new(runState.Map);
		if (!wrapper.AppendShopBeforeBoss(marker) || wrapper.CreatedShopPoint is not { } shopPoint)
		{
			return false;
		}

		runState.Map = wrapper;
		foreach (Player player in runState.Players)
		{
			RzdiyHex115Rune? rune = player.GetRelic<RzdiyHex115Rune>();
			if (rune == null)
			{
				continue;
			}

			rune.SavedShopAct = actIndex;
			rune.SavedShopCol = shopPoint.coord.col;
			rune.SavedShopRow = shopPoint.coord.row;
		}

		RunManager.Instance.InvokeMapChanged(clearDrawings: false);
		PackLog.Info("Rzdiy115", $"Added special shop node to current map in act {actIndex} (AfterObtained).");
		return true;
	}

	public override ActMap ModifyGeneratedMapLate(IRunState runState, ActMap map, int actIndex)
	{
		if (map is RzdiyExtraShopActMap)
		{
			return map;
		}

		if (map is not (StandardActMap or HextechNodeActMap or SpoilsActMap or SavedActMap))
		{
			return map;
		}

		if (runState.Players.All(static p => p.GetRelic<RzdiyHex115Rune>() == null))
		{
			return map;
		}

		// 2026-12-22 round123：读档时 map 是 SavedActMap（不是 RzdiyExtraShopActMap），
		// 其中已包含上一份存档里 AppendShopBeforeBoss 追加的特殊商店。旧代码只靠类型识别会把它当普通图，
		// 再 Append 一个 → 读档一次多一个特殊商店节点/行，且旧节点失去 Quest。
		// 先按存档里保存的本幕坐标认回已有特殊商店：仅补星空 Quest，不再追加。
		if (TryReuseSavedSpecialShop(runState, map, actIndex))
		{
			return map;
		}

		RzdiyExtraShopActMap wrapper = new(map);
		if (!wrapper.AppendShopBeforeBoss(this))
		{
			return map;
		}

		if (wrapper.CreatedShopPoint is { } shopPoint)
		{
			RecordShopPoint(runState, actIndex, shopPoint);
		}

		PackLog.Info("Rzdiy115", $"Added special shop node to act {actIndex}.");
		return wrapper;
	}

	// 把本幕特殊商店坐标写回所有 115 持有者（原来只写触发 ModifyGeneratedMapLate 的第一个 holder，
	// 其余人的 SavedShopAct 会一直停在旧幕，读档后 AfterMapGenerated 无法恢复其 Quest 星标）。
	private static void RecordShopPoint(IRunState runState, int actIndex, MapPoint shopPoint)
	{
		foreach (Player player in runState.Players)
		{
			RzdiyHex115Rune? rune = player.GetRelic<RzdiyHex115Rune>();
			if (rune == null)
			{
				continue;
			}

			rune.SavedShopAct = actIndex;
			rune.SavedShopCol = shopPoint.coord.col;
			rune.SavedShopRow = shopPoint.coord.row;
		}
	}

	// SavedActMap 读档恢复（Quests 不序列化）：若任一 holder 存档坐标在最终 map 上是 Shop，
	// 认它为本幕特殊商店并只补 Quest / 归一化所有 holder 的 SavedShop 坐标，不再重复 Append。
	private static bool TryReuseSavedSpecialShop(IRunState runState, ActMap map, int actIndex)
	{
		foreach (Player player in runState.Players)
		{
			RzdiyHex115Rune? rune = player.GetRelic<RzdiyHex115Rune>();
			if (rune == null
				|| rune.SavedShopAct != actIndex
				|| rune.SavedShopCol < 0
				|| rune.SavedShopRow < 0)
			{
				continue;
			}

			MapPoint? point = map.GetPoint(rune.SavedShopCol, rune.SavedShopRow);
			if (point == null || point.PointType != MapPointType.Shop)
			{
				continue;
			}

			foreach (Player other in runState.Players)
			{
				RzdiyHex115Rune? otherRune = other.GetRelic<RzdiyHex115Rune>();
				if (otherRune != null)
				{
					otherRune.SavedShopAct = actIndex;
					otherRune.SavedShopCol = rune.SavedShopCol;
					otherRune.SavedShopRow = rune.SavedShopRow;
				}
			}

			if (!point.Quests.Any(static q => q is RzdiyHex115Rune))
			{
				point.AddQuest(rune);
			}

			PackLog.Info("Rzdiy115", $"Reused saved special shop at ({rune.SavedShopCol},{rune.SavedShopRow}) in act {actIndex}; skipped duplicate append.");
			return true;
		}

		return false;
	}

	// 读档/重进后 Quests 不会从 SerializableMapPoint 反序列化；按存档里的坐标把 Quest 星标重新挂上。
	// round123：只认本幕 SavedShopAct 指向的 Shop 节点，并清掉地图上其它 RzdiyHex115Rune 旧标签
	// （跨层残留/抄来的 Quest），不碰其它符文的 Quest（尤其 SpoilsMap 藏宝图标记）。
	public override Task AfterMapGenerated(ActMap map, int actIndex)
	{
		MapPoint? point = null;
		if (actIndex == _savedShopAct && _savedShopCol >= 0 && _savedShopRow >= 0)
		{
			point = map.GetPoint(_savedShopCol, _savedShopRow);
			if (point != null && point.PointType != MapPointType.Shop) point = null;
		}

		foreach (MapPoint p in map.GetAllMapPoints())
		{
			if (ReferenceEquals(p, point)) continue;
			foreach (RzdiyHex115Rune stale in p.Quests.OfType<RzdiyHex115Rune>().ToList())
			{
				p.RemoveQuest(stale);
			}
		}

		if (point != null && !point.Quests.Contains(this))
		{
			point.AddQuest(this);
		}

		return Task.CompletedTask;
	}

	// 地图上的"特殊商店"用本符文的 Quest 星标标记；进店时只保留商店稀有度遗物。
	// MerchantInventory 在 MerchantRoom.EnterInternal 的 OnMerchantEntered 时就已按原版建好并随即建 UI，
	// 没有可在其之前介入的模型钩子，故对 OnMerchantEntered 加针对性的 Postfix。
	// 卖完后的补货由 SpecialShopRelicRarityPatch 在 FillSlot 入口强制为 Shop 稀有度，整间店从头到尾只出商店遗物。
	[HarmonyPatch(typeof(MerchantSynchronizer), nameof(MerchantSynchronizer.OnMerchantEntered))]
	[PackPatch("rune.rdiy-115.shop-inventory", "会员卡：特殊商店只售商店遗物", Hexes = [typeof(RzdiyHex115Rune)])]
	private static class ExtraShopInventoryPatch
	{
		[HarmonyPostfix]
		private static void Postfix()
		{
			try
			{
				RunState? runState = RunManager.Instance.DebugOnlyGetState();
				if (runState == null || !IsSpecialShopActive())
				{
					return;
				}

				foreach (Player player in runState.Players)
				{
					if (player.GetRelic<RzdiyHex115Rune>() == null)
					{
						continue;
					}

					MerchantInventory inventory = RunManager.Instance.MerchantSynchronizer.GetInventoryFor(player);
					FilterSpecialShopInventory(inventory);
				}
			}
			catch (Exception ex)
			{
				PackLog.Warn("Rzdiy115", $"Special shop filtering failed: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}

	internal static bool IsSpecialShopActive()
	{
		RunState? runState = RunManager.Instance.DebugOnlyGetState();
		if (runState == null || runState.CurrentMapCoord is not { } coord)
		{
			return false;
		}

		if (!runState.Players.Any(static player => player.GetRelic<RzdiyHex115Rune>() != null))
		{
			return false;
		}

		MapPoint? point = runState.Map.GetPoint(coord);
		if (point != null && point.Quests.Any(static quest => quest is RzdiyHex115Rune))
		{
			return true;
		}

		// 读档/重生成后 Quests 可能丢失：再用保存的本幕特殊商店坐标兜底。
		foreach (Player player in runState.Players)
		{
			RzdiyHex115Rune? rune = player.GetRelic<RzdiyHex115Rune>();
			if (rune != null
				&& rune.SavedShopAct == runState.CurrentActIndex
				&& rune.SavedShopCol == coord.col
				&& rune.SavedShopRow == coord.row)
			{
				return true;
			}
		}
		return false;
	}

	// 115 的 FilterSpecialShopInventory 可能把货架删到不足 3 件（例如 063 混池中的先古位被滤掉），
	// 但 NMerchantInventory 的 3 个 Relic 子节点仍 Visible 且 Entry=null → UpdateNavigation 访问 Entry 抛
	// NullReferenceException，商店房间 _Ready 失败=卡死。这里把空缺货位用 Shop 稀有度补回 3 格。
	private const int SpecialShopRelicSlots = 3;

	private static void EnsureSpecialShopRelicSlots(MerchantInventory inventory)
	{
		if (inventory.RelicEntries is not List<MerchantRelicEntry> relicEntries)
		{
			return;
		}

		// 必须补 Model.Rarity==Shop 的货，否则 OnMerchantEntered 的第二次 Filter 会再删掉它，回到 <3 卡死。
		for (int guard = 0; relicEntries.Count < SpecialShopRelicSlots && guard < 8; guard++)
		{
			Player player = inventory.Player;
			MerchantRelicEntry replacement = new(RelicRarity.Shop, player);
			if (replacement.Model is { Rarity: RelicRarity.Shop })
			{
				relicEntries.Add(replacement);
				continue;
			}

			// GrabBag 的 Shop 池耗尽时会回退 Circlet(None)：直接从未耗尽的 ModelDb 商店稀有度表里补，
			// 优先未在货架上的；全部用完则允许重复（至少保证 UI 3 个 Relic 子节点有 Entry，不 NRE）。
			HashSet<string> usedIds = relicEntries
				.Select(static entry => entry.Model?.Id.Entry ?? string.Empty)
				.ToHashSet(StringComparer.Ordinal);
			List<RelicModel> shopPool = ModelDb.AllRelics
				.Where(static relic => relic.Rarity == RelicRarity.Shop && relic.IsAllowedInShops)
				.OrderBy(static relic => relic.Id.Entry, StringComparer.Ordinal)
				.ToList();
			RelicModel? chosen = shopPool.FirstOrDefault(relic => !usedIds.Contains(relic.Id.Entry)) ?? shopPool.FirstOrDefault();
			if (chosen == null)
			{
				break;
			}
			relicEntries.Add(new MerchantRelicEntry(chosen.ToMutable(), player));
		}
	}

	// 在 MerchantInventory.Setup 之前再过滤一次：CreateForNormalMerchant -> Setup 期间原版在 OnMerchantEntered 内部执行，
	// 若其 Postfix 因时序/其它模组后处理漏掉，这里仍能保证进 UI 前清掉卡牌/药水/非商店附魔遗物。
	[HarmonyPatch(typeof(MerchantInventory), nameof(MerchantInventory.Setup))]
	[PackPatch("rune.rdiy-115.shop-inventory-setup", "会员卡：特殊商店只售商店遗物", Hexes = [typeof(RzdiyHex115Rune)])]
	private static class SpecialShopInventorySetupPatch
	{
		[HarmonyPrefix]
		private static void Prefix(MerchantInventory __instance)
		{
			try
			{
				if (__instance.Player.GetRelic<RzdiyHex115Rune>() == null || !IsSpecialShopActive())
				{
					return;
				}

				FilterSpecialShopInventory(__instance);
				int filteredRelics = __instance.RelicEntries.Count;
				EnsureSpecialShopRelicSlots(__instance);
				PackLog.Info("Rzdiy115", $"Special shop filtered at inventory setup: relics={filteredRelics}->{__instance.RelicEntries.Count}, cards={__instance.CharacterCardEntries.Count + __instance.ColorlessCardEntries.Count}, potions={__instance.PotionEntries.Count}.");
			}
			catch (Exception ex)
			{
				PackLog.Warn("Rzdiy115", $"Special shop setup filter failed: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}

	// 2026-12-21：会员卡(115)的两条同场触发修复。
	// 115 的 FilterSpecialShopInventory 会把卡牌/药水/删牌服务清空（特殊商店只留商店遗物），但 NMerchantInventory.Initialize
	// 只把“容器本身”SetVisible(false)，空容器里的 5 个卡槽/2 个无色槽/3 个药水槽仍是 Visible 且从未 FillSlot → Entry == null。
	// 原版 UpdateNavigation 的 GetWrappedStockedSlotInRow/GetClosestStockedSlot 会访问这些 Entry → NullReferenceException，
	// 使 NMerchantRoom._Ready 抛异常、房间永远进不去（玩家看到“死机”）。另外 _cardRemovalNode 被置 null 后仍被无条件列入导航。
	// 在 UpdateNavigation 前清理 Entry==null 的空槽节点并摘掉空删牌节点，只保留真正填充的遗物槽；所有改动只在特殊商店生效。
	// 会员卡本身就会触发；极速追杀只是把地图多两层精英后走到同一个特殊商店，不是根因。
	[HarmonyPatch(typeof(NMerchantInventory), "UpdateNavigation")]
	[PackPatch("rune.rdiy-115.shop-navigation", "会员卡：特殊商店只售商店遗物", Hexes = [typeof(RzdiyHex115Rune)])]
	private static class SpecialShopNavigationSanitizePatch
	{
		private static readonly BindingFlags InstancePrivate = BindingFlags.Instance | BindingFlags.NonPublic;
		private static readonly string[] SlotContainerFields =
		[
			"_characterCardContainer", "_colorlessCardContainer", "_relicContainer", "_potionContainer", "_blitzContainer"
		];

		[HarmonyPrefix]
		private static void Prefix(NMerchantInventory __instance)
		{
			try
			{
				if (!IsSpecialShopActive() || __instance.Inventory == null)
				{
					return;
				}

				int removed = 0;
				foreach (string fieldName in SlotContainerFields)
				{
					FieldInfo? field = typeof(NMerchantInventory).GetField(fieldName, InstancePrivate);
					if (field?.GetValue(__instance) is not Control container)
					{
						continue;
					}

					List<Node> emptySlots = [];
					foreach (Node child in container.GetChildren())
					{
						if (child is NMerchantSlot slot && slot.Entry == null)
						{
							emptySlots.Add(child);
						}
					}

					foreach (Node child in emptySlots)
					{
						container.RemoveChild(child);
						child.QueueFree();
						removed++;
					}
				}

				FieldInfo? removalField = typeof(NMerchantInventory).GetField("_cardRemovalNode", InstancePrivate);
				if (removalField?.GetValue(__instance) is NMerchantCardRemoval removal && removal.Entry == null)
				{
					removal.Visible = false;
					removalField.SetValue(__instance, null);
					removed++;
				}

				if (removed > 0)
				{
					PackLog.Info("Rzdiy115", $"Pruned {removed} empty shop slot(s) before navigation (null Entry/NMerchantSlot).");
				}
			}
			catch (Exception ex)
			{
				PackLog.Warn("Rzdiy115", $"Special shop navigation sanitize failed: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}

	// 买走商店遗物后 MerchantRelicEntry.RestockAfterPurchase 会按随机稀有度补货；
	// 在 FillSlot 入口把"特殊商店"内的补货稀有度钉死为 Shop，保证从头到尾只卖商店遗物。
	[HarmonyPatch(typeof(MerchantRelicEntry), "FillSlot", new[] { typeof(RelicRarity), typeof(IEnumerable<RelicModel>) })]
	[PackPatch("rune.rdiy-115.shop-relic-restock", "会员卡：特殊商店只售商店遗物", Hexes = [typeof(RzdiyHex115Rune)])]
	private static class SpecialShopRelicRarityPatch
	{
		[HarmonyPrefix]
		private static void Prefix(ref RelicRarity rarity)
		{
			try
			{
				if (rarity != RelicRarity.Shop && IsSpecialShopActive())
				{
					rarity = RelicRarity.Shop;
				}
			}
			catch (Exception ex)
			{
				PackLog.Warn("Rzdiy115", $"Special shop rarity guard failed: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}

	// 海克斯选择发生在本幕地图生成之后：选到本符文时若还在出生点，按既有的地图符文做法同种重生成当前幕地图，
	// 让 ModifyGeneratedMapLate 有机会把特殊商店节点加进本地图。
	[HarmonyPatch]
	[PackPatch("rune.rdiy-115.map-refresh", "会员卡：选到后刷新本地图", Hexes = [typeof(RzdiyHex115Rune)])]
	private static class MapRefreshAfterSelectionPatch
	{
		[HarmonyTargetMethod]
		private static MethodBase? TargetMethod()
		{
			Type? coordinator = typeof(HextechRelicBase).Assembly.GetType("HextechRunes.HextechRuneSelectionCoordinator");
			return coordinator?
				.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
				.FirstOrDefault(static method => method.Name == "CompleteStageAsync" && method.GetParameters().Length == 4);
		}

		[HarmonyPostfix]
		// 0.11.0：CompleteStageAsync 第一参改为 StageSelectionSession，用 __0/__2 按位置接参并反射其 Run。
		private static void Postfix(object? __0, int __2, ref Task __result)
		{
			RunState? runState = PackMapRuneRefreshPatch.GetSessionRun(__0);
			if (runState == null)
			{
				return;
			}

			__result = AfterSelectionAsync(__result, runState, __2);
		}

		private static async Task AfterSelectionAsync(Task original, RunState runState, int actIndex)
		{
			await original;
			try
			{
				if (runState.CurrentActIndex != actIndex
					|| runState.Players.All(static p => p.GetRelic<RzdiyHex115Rune>() == null)
					|| runState.Map is RzdiyExtraShopActMap
					|| runState.Map is not (StandardActMap or HextechNodeActMap or SpoilsActMap or SavedActMap)
					|| runState.VisitedMapCoords.Any(static c => c.row > 0)
					|| (runState.CurrentMapCoord is { } current && current.row > 0))
				{
					return;
				}

				PackLog.Info("Rzdiy115", $"Rune selected after map generation; regenerating act {actIndex} for the extra shop node.");
				await RunManager.Instance.GenerateMap();
				AbstractRoom? preFinished = runState.CurrentRoom is EventRoom { IsPreFinished: true } ? runState.CurrentRoom : null;
				await SaveManager.Instance.SaveRun(preFinished, saveProgress: false);
			}
			catch (Exception ex)
			{
				PackLog.Warn("Rzdiy115", $"Map refresh after selection failed: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}

	private static void FilterSpecialShopInventory(MerchantInventory inventory)
	{
		ClearList(inventory.CharacterCardEntries);
		ClearList(inventory.ColorlessCardEntries);
		ClearList(inventory.PotionEntries);
		if (inventory.RelicEntries is List<MerchantRelicEntry> relicEntries)
		{
			relicEntries.RemoveAll(static entry => entry.Model?.Rarity != RelicRarity.Shop);
		}

		if (inventory.CardRemovalEntry != null)
		{
			typeof(MerchantInventory)
				.GetProperty(nameof(MerchantInventory.CardRemovalEntry))
				?.GetSetMethod(nonPublic: true)
				?.Invoke(inventory, [null]);
		}
	}

	private static void ClearList<T>(IReadOnlyList<T> list)
	{
		if (list is List<T> mutable)
		{
			mutable.Clear();
		}
	}
}
