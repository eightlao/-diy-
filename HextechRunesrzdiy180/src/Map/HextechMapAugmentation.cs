using System.Globalization;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Runs;

namespace HextechRunes;

/// <summary>
/// 地图类海克斯（稀世珍宝/极速追杀/探索者）的改图器。
/// - 稀世珍宝：随机把 8 个既有普通节点“改类型”为 Treasure（不选原宝箱），不新增边、不改坐标 → 路线绘制与标准地图完全一致。
/// - 极速追杀：在 Boss 前追加 2 层全是 Elite 的节点（各列与上一行对齐，末行休息点→精英1→精英2→Boss），不改既有行号。
/// - 探索者：在地图末尾、Boss 之前追加一行 2 个 Unknown 节点（每个节点从末行父点分出并汇入 Boss），不改既有行号/历史索引。
/// </summary>
internal sealed class HextechNodeActMap : ActMap
{
	private MapPoint?[,] _grid;
	private readonly MapPoint _boss;
	private readonly MapPoint _start;
	private readonly MapPoint? _secondBoss;
	private readonly HashSet<string> _appliedKeys = new(StringComparer.Ordinal);

	internal HextechNodeActMap(ActMap inner)
	{
		int cols = inner.GetColumnCount();
		int rows = inner.GetRowCount();
		_grid = new MapPoint?[cols, rows];

		HashSet<MapPoint> gridPoints = inner.GetAllMapPoints().ToHashSet();
		List<MapPoint> allPoints = [];
		HashSet<MapPoint> seen = [];
		void Visit(MapPoint point)
		{
			if (!seen.Add(point)) return;
			allPoints.Add(point);
			foreach (MapPoint child in point.Children) Visit(child);
			foreach (MapPoint parent in point.parents) Visit(parent);
		}
		foreach (MapPoint point in inner.GetAllMapPoints()) Visit(point);
		Visit(inner.StartingMapPoint);
		Visit(inner.BossMapPoint);
		if (inner.SecondBossMapPoint != null) Visit(inner.SecondBossMapPoint);
		foreach (MapPoint point in inner.startMapPoints) Visit(point);

		Dictionary<MapPoint, MapPoint> copies = new();
		foreach (MapPoint point in allPoints)
		{
			MapPoint copy = new(point.coord.col, point.coord.row)
			{
				PointType = point.PointType,
				CanBeModified = point.CanBeModified
			};
			copies[point] = copy;
			if (gridPoints.Contains(point) && point.coord.col >= 0 && point.coord.col < cols && point.coord.row >= 0 && point.coord.row < rows)
			{
				_grid[point.coord.col, point.coord.row] = copy;
			}
		}

		foreach (MapPoint point in allPoints)
		{
			MapPoint copy = copies[point];
			foreach (MapPoint child in point.Children)
			{
				if (copies.TryGetValue(child, out MapPoint? copiedChild)) copy.AddChildPoint(copiedChild);
			}
			foreach (AbstractModel quest in point.Quests) copy.AddQuest(quest);
		}

		foreach (MapPoint point in inner.startMapPoints) startMapPoints.Add(copies[point]);
		_start = copies[inner.StartingMapPoint];
		_boss = copies[inner.BossMapPoint];
		_secondBoss = inner.SecondBossMapPoint == null ? null : copies[inner.SecondBossMapPoint];
	}

	public override MapPoint BossMapPoint => _boss;
	public override MapPoint StartingMapPoint => _start;
	public override MapPoint? SecondBossMapPoint => _secondBoss;
	protected override MapPoint?[,] Grid => _grid;

	internal bool HasApplied(string key) => _appliedKeys.Contains(key);

	/// <summary>把既有普通节点改类型：零拓扑变化（不增删边、不动 coord），因此原版路线显示不变。</summary>
	internal int ConvertNodes(IRunState runState, MapPointType targetType, int count, string key, int minOrderIndex = -1)
	{
		if (!_appliedKeys.Add(key) || count <= 0) return 0;
		RunState state = (RunState)runState;
		int rows = GetRowCount();
		List<MapPoint> all = [];
		if (minOrderIndex >= 0)
		{
			// 藏宝图 SpoilsActMap 把唯一中央宝箱当作 SpoilsCoord（GetAllMapPoints 列优先取第一个 Treasure）。
			// 保留原中央宝箱仍是第一个 Treasure：只从它之后（列优先枚举顺序）的节点里改稀世珍宝。
			all = GetAllMapPoints().Skip(minOrderIndex + 1).ToList();
		}
		else
		{
			for (int r = 0; r < rows; r++)
			{
				for (int c = 0; c < GetColumnCount(); c++)
				{
					if (_grid[c, r] is { } point) all.Add(point);
				}
			}
		}

		int converted = 0;
		HashSet<int> usedRows = [];
		// 随机选：pass 0 优先来自不同行；pass 1 允许同行多个。tier 0→3 逐步放宽资格；
		// 始终只从 Monster/Unknown 候选里抽（不会选到原宝箱/休息点/商店/精英）。
		// 用 StableRandom 而非运行中 RNG，保证同 seed 的地图刷新/读档得到同一组节点。
		// 候选按 row-major 原序固定，抽签只依赖 runseed+act+floor+salt+converted+pass+tier。
		for (int pass = 0; pass < 2 && converted < count; pass++)
		{
			for (int tier = 0; tier < 4 && converted < count; tier++)
			{
				while (converted < count)
				{
					List<MapPoint> candidates = all
						.Where(point => IsConversionCandidate(point, rows, tier))
						.Where(point => pass == 1 || !usedRows.Contains(point.coord.row))
						.ToList();
					if (candidates.Count == 0) break;
					int pickIndex = HextechStableRandom.Index(
						state,
						candidates.Count,
						"rare-treasure-nodes",
						key,
						pass.ToString(CultureInfo.InvariantCulture),
						tier.ToString(CultureInfo.InvariantCulture),
						converted.ToString(CultureInfo.InvariantCulture));
					MapPoint pick = candidates[pickIndex];
					pick.PointType = targetType;
					pick.CanBeModified = false;
					usedRows.Add(pick.coord.row);
					converted++;
				}
			}
		}

		HextechLog.Info("Map", $"HextechNodeActMap convert {targetType} nodes key={key} requested={count} converted={converted}");
		return converted;
	}

	/// <summary>旧版确定性选点（供非稀世珍宝的其它改图调用）；稀世珍宝走 ConvertNodes(IRunState,...) 随机版。</summary>
	internal int ConvertNodes(MapPointType targetType, int count, string key)
	{
		if (!_appliedKeys.Add(key) || count <= 0) return 0;
		int rows = GetRowCount();
		List<MapPoint> all = [];
		for (int r = 0; r < rows; r++)
		{
			for (int c = 0; c < GetColumnCount(); c++)
			{
				if (_grid[c, r] is { } point) all.Add(point);
			}
		}

		int converted = 0;
		HashSet<int> usedRows = [];
		// pass 0: 优先分散到不同行；pass 1: 允许同一行多个。tier 0→3 逐步放宽行内特殊类型限制。
		for (int pass = 0; pass < 2 && converted < count; pass++)
		{
			for (int tier = 0; tier < 4 && converted < count; tier++)
			{
				while (converted < count)
				{
					int targetRow = 2 + (int)Math.Floor((rows - 4) * ((converted + 1.0) / (count + 1)));
					MapPoint? pick = all
						.Where(point => IsConversionCandidate(point, rows, tier))
						.Where(point => pass == 1 || !usedRows.Contains(point.coord.row))
						.OrderBy(point => Math.Abs(point.coord.row - targetRow))
						.ThenBy(static point => point.coord.col)
						.FirstOrDefault();
					if (pick == null) break;
					pick.PointType = targetType;
					pick.CanBeModified = false;
					usedRows.Add(pick.coord.row);
					converted++;
				}
			}
		}

		HextechLog.Info("Map", $"HextechNodeActMap convert {targetType} nodes key={key} requested={count} converted={converted}");
		return converted;
	}

	private bool IsConversionCandidate(MapPoint point, int rows, int tier)
	{
		if (point.coord.row < 2 || point.coord.row > rows - 2) return false;
		if (tier == 0)
		{
			if (!point.CanBeModified || point.PointType != MapPointType.Monster) return false;
			if (RowHasSpecialType(point.coord.row)) return false;
			return !point.parents.Any(static p => p.PointType is MapPointType.Treasure or MapPointType.RestSite)
				&& !point.Children.Any(static p => p.PointType is MapPointType.Treasure or MapPointType.RestSite);
		}
		if (tier == 1) return point.CanBeModified && point.PointType == MapPointType.Monster;
		if (tier == 2) return point.CanBeModified && point.PointType is MapPointType.Monster or MapPointType.Unknown;
		return point.PointType is MapPointType.Monster or MapPointType.Unknown;
	}

	private bool RowHasSpecialType(int row)
	{
		for (int c = 0; c < GetColumnCount(); c++)
		{
			if (_grid[c, row] is { } point && point.PointType is MapPointType.Treasure or MapPointType.RestSite or MapPointType.Shop or MapPointType.Elite)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// 通用“Boss 前追加整层节点”：极速追杀追加 2 层 Elite，宝藏发掘追加 1 层 RestSite（全是篝火）。
	/// 末行每个节点接到第一层对应列的节点，逐层同列向后，最后一层接 Boss；
	/// 只改 Boss.coord.row（+layerCount），不移动既有行号/历史索引；只移除末行到 Boss 的直接边。
	/// 每层节点数 = 追加前末行节点数（各列一一对应）。
	/// </summary>
	internal int AppendEliteLayersBeforeBoss(int layerCount, string key)
		=> AppendLayersBeforeBoss(MapPointType.Elite, layerCount, key);

	internal int AppendRestSiteLayersBeforeBoss(int layerCount, string key)
		=> AppendLayersBeforeBoss(MapPointType.RestSite, layerCount, key);

	private int AppendLayersBeforeBoss(MapPointType pointType, int layerCount, string key)
	{
		if (!_appliedKeys.Add(key) || layerCount <= 0) return 0;
		int cols = GetColumnCount();
		int oldRows = GetRowCount();
		List<MapPoint> lastRow = GetPointsInRow(oldRows - 1).OrderBy(static point => point.coord.col).ToList();
		if (lastRow.Count == 0) return 0;

		int newRows = oldRows + layerCount;
		MapPoint?[,] newGrid = new MapPoint?[cols, newRows];
		for (int r = 0; r < oldRows; r++)
		{
			for (int c = 0; c < cols; c++) newGrid[c, r] = _grid[c, r];
		}
		_grid = newGrid;

		List<MapPoint> previous = lastRow;
		int added = 0;
		for (int layer = 0; layer < layerCount; layer++)
		{
			int row = oldRows + layer;
			List<MapPoint> current = [];
			if (layer == 0)
			{
				HashSet<int> usedCols = [];
				foreach (MapPoint parent in lastRow)
				{
					int col = FindFreeColumn(parent.coord.col, usedCols);
					if (col < 0) continue;
					MapPoint node = new(col, row)
					{
						PointType = pointType,
						CanBeModified = false
					};
					newGrid[col, row] = node;
					usedCols.Add(col);
					current.Add(node);
					added++;
					if (parent.Children.Contains(_boss)) parent.RemoveChildPoint(_boss);
					parent.AddChildPoint(node);
				}
			}
			else
			{
				foreach (MapPoint parent in previous)
				{
					MapPoint node = new(parent.coord.col, row)
					{
						PointType = pointType,
						CanBeModified = false
					};
					newGrid[parent.coord.col, row] = node;
					current.Add(node);
					added++;
					parent.AddChildPoint(node);
				}
			}
			previous = current;
		}

		foreach (MapPoint node in previous) node.AddChildPoint(_boss);
		if (added > 0)
		{
			MapCoord bossCoord = _boss.coord;
			bossCoord.row = newRows;
			_boss.coord = bossCoord;
			// round138：双 Boss 时 SecondBoss 不能留在旧行——只移 Boss 会让两者 coord 撞车，
			// 首 Boss 胜利后点第二 Boss 实际投到原 coord，AddVisitedMapCoord 判已访问直接 return → 地图卡死。
			if (_secondBoss != null)
			{
				MapCoord secondCoord = _secondBoss.coord;
				secondCoord.row += (newRows - oldRows);
				_secondBoss.coord = secondCoord;
			}
		}

		HextechLog.Info("Map", $"HextechNodeActMap append {layerCount} {pointType} layers before boss key={key} nodes={added}");
		return added;
	}

	private int FindFreeColumn(int preferred, HashSet<int> usedCols)
	{
		if (!usedCols.Contains(preferred)) return preferred;
		for (int delta = 1; delta < GetColumnCount(); delta++)
		{
			if (preferred - delta >= 0 && !usedCols.Contains(preferred - delta)) return preferred - delta;
			if (preferred + delta < GetColumnCount() && !usedCols.Contains(preferred + delta)) return preferred + delta;
		}
		return -1;
	}

	/// <summary>
	/// 探索者：在地图末尾（Boss 前）追加一行 count 个 Unknown 节点。
	/// 每个新节点接在末行一个原父点与 Boss 之间（父点→新节点→Boss），只改 Boss 的 coord.row（+1），不改任何既有行号。
	/// </summary>
	internal int AppendNodesBeforeBoss(MapPointType type, int count, string key)
	{
		if (!_appliedKeys.Add(key) || count <= 0) return 0;
		int cols = GetColumnCount();
		int oldRows = GetRowCount();
		int newRow = oldRows;
		List<MapPoint> lastRow = GetPointsInRow(oldRows - 1).OrderBy(static point => point.coord.col).ToList();
		List<MapPoint> parentPool = lastRow.Where(point => point.Children.Contains(_boss)).ToList();
		if (parentPool.Count == 0) parentPool = lastRow;
		if (parentPool.Count == 0) return 0;

		MapPoint?[,] newGrid = new MapPoint?[cols, oldRows + 1];
		for (int r = 0; r < oldRows; r++)
		{
			for (int c = 0; c < cols; c++) newGrid[c, r] = _grid[c, r];
		}

		HashSet<int> usedCols = [];
		int added = 0;
		for (int i = 0; i < count && parentPool.Count > 0; i++)
		{
			int targetIndex = (int)Math.Round((parentPool.Count - 1) * ((i + 0.5) / count));
			MapPoint parent = parentPool[Math.Clamp(targetIndex, 0, parentPool.Count - 1)];
			parentPool.Remove(parent);
			int col = parent.coord.col;
			if (usedCols.Contains(col))
			{
				int alternate = -1;
				for (int delta = 1; delta < cols; delta++)
				{
					if (col - delta >= 0 && !usedCols.Contains(col - delta) && newGrid[col - delta, newRow] == null) { alternate = col - delta; break; }
					if (col + delta < cols && !usedCols.Contains(col + delta) && newGrid[col + delta, newRow] == null) { alternate = col + delta; break; }
				}
				if (alternate < 0) continue;
				col = alternate;
			}
			MapPoint node = new(col, newRow)
			{
				PointType = type,
				CanBeModified = false
			};
			newGrid[col, newRow] = node;
			usedCols.Add(col);
			if (parent.Children.Contains(_boss)) parent.RemoveChildPoint(_boss);
			parent.AddChildPoint(node);
			node.AddChildPoint(_boss);
			added++;
		}

		if (added > 0)
		{
			_grid = newGrid;
			MapCoord bossCoord = _boss.coord;
			bossCoord.row = oldRows + 1;
			_boss.coord = bossCoord;
			// round138：同 AppendLayersBeforeBoss——双 Boss 时 SecondBoss 也下移 1 行，避免与 Boss coord 相撞。
			if (_secondBoss != null)
			{
				MapCoord secondCoord = _secondBoss.coord;
				secondCoord.row += 1;
				_secondBoss.coord = secondCoord;
			}
		}

		HextechLog.Info("Map", $"HextechNodeActMap append {type} nodes before boss key={key} requested={count} added={added}");
		return added;
	}
}

internal static class HextechMapAugmentation
{
	internal static ActMap Apply(IRunState runState, ActMap map, int actIndex)
	{
		if (map is not (StandardActMap or SpoilsActMap)) return map;
		bool isSpoils = map is SpoilsActMap;
		bool hasRareTreasure = runState.Players.Any(static p => p.GetRelic<RareTreasureRune>() != null);
		bool hasRapidHunt = runState.Players.Any(static p => p.GetRelic<RapidHuntRune>() != null);
		bool hasExplorer = runState.Players.Any(static p => p.GetRelic<ExplorerRune>() != null);
		if (!hasRareTreasure && !hasRapidHunt && !hasExplorer) return map;

		int spoilsMinOrder = -1;
		if (isSpoils)
		{
			// 藏宝图 SpoilsActMap 的 SpoilsCoord 由 SpoilsMap.ModifyGeneratedMapLate 用“第一个 Treasure”认。
			// 只改中央宝箱之后列优先顺序的节点，保证它仍是第一个 Treasure（读档/ModifyGeneratedMapLate 都安全）。
			spoilsMinOrder = map.GetAllMapPoints().ToList().FindIndex(static p => p.PointType == MapPointType.Treasure);
		}

		HextechNodeActMap wrapper = new(map);
		if (hasRareTreasure)
		{
			if (isSpoils && spoilsMinOrder < 0)
			{
				HextechLog.Warn("Map", "SpoilsActMap has no center Treasure; skipping rare-treasure conversion to preserve 藏宝图.");
			}
			else
			{
				wrapper.ConvertNodes(runState, MapPointType.Treasure, 18, "rare-treasure", spoilsMinOrder);
			}
		}
		if (hasRapidHunt) wrapper.AppendEliteLayersBeforeBoss(2, "rapid-hunt");
		if (hasExplorer) wrapper.AppendNodesBeforeBoss(MapPointType.Unknown, 2, "explorer");
		return wrapper;
	}

	internal static bool HasAnyMapRune(IRunState runState)
	{
		return runState.Players.Any(static p =>
			p.GetRelic<RareTreasureRune>() != null
			|| p.GetRelic<RapidHuntRune>() != null
			|| p.GetRelic<ExplorerRune>() != null);
	}

	/// <summary>海克斯选择发生在当幕地图生成之后；选到地图类海克斯且尚未离开出生点时，同 seed 重生成本幕地图。</summary>
	internal static async Task RefreshCurrentActMapIfNeededAsync(RunState runState, int actIndex)
	{
		try
		{
			if (actIndex != runState.CurrentActIndex) return;
			// 藏宝图 SpoilsActMap 也可用同 seed 重生（生成后会再次由 SpoilsMap.ModifyGeneratedMap 产出同样特殊图）。
			if (runState.Map is not (StandardActMap or HextechNodeActMap or SpoilsActMap or RzdiyExtraShopActMap)) return;
			if (!HasAnyMapRune(runState)) return;
			if ((runState.Map is HextechNodeActMap || runState.Map is RzdiyExtraShopActMap)
				&& IsFullyApplied(runState.Map, runState)) return;
			if (runState.VisitedMapCoords.Any(static c => c.row > 0)) return;
			if (runState.CurrentMapCoord is { } coord && coord.row > 0) return;

			HextechLog.Info("Mayhem", $"Map rune chosen in act {actIndex}; regenerating current act map");
			await RunManager.Instance.GenerateMap();
		}
		catch (Exception ex)
		{
			HextechLog.Warn("Mayhem", $"Map rune current-act regeneration skipped: {ex.GetType().Name}: {ex.Message}");
		}
	}

	private static bool IsFullyApplied(ActMap map, IRunState runState)
	{
		bool HasApplied(string key) => map switch
		{
			HextechNodeActMap nodeMap => nodeMap.HasApplied(key),
			RzdiyExtraShopActMap extraShopMap => extraShopMap.HasAppliedFromNode(key),
			_ => false
		};
		if (runState.Players.Any(static p => p.GetRelic<RareTreasureRune>() != null) && !HasApplied("rare-treasure")) return false;
		if (runState.Players.Any(static p => p.GetRelic<RapidHuntRune>() != null) && !HasApplied("rapid-hunt")) return false;
		if (runState.Players.Any(static p => p.GetRelic<ExplorerRune>() != null) && !HasApplied("explorer")) return false;
		return true;
	}
}


// ============================================================================
// 2026-12-22 round131：火堆地图兼容
// A) 原版 NMapScreen.RecalculateTravelability 对「最后一行（boss 前火堆）」有快路径：
//    只把 BossMapPoint 标 Travelable 就 return，没有调用 MapTravel.GetTravelablePointsFrom。
//    因此修复前 072 联谊之火（同层横移）、074 回溯之火（上一行回退）在这一行完全看不到候选；
//    073 飞翔之火在该行也无从调用 ShouldAllowFreeTravel（该行下一行只有 Boss）。
//    062 宝藏发掘在 Boss 前追加的整层 RestSite 正是「最后一行」，所以同样被快路径挡住 → 看起来像冲突。
//    Postfix 在快路径之后补调 MapTravel.GetTravelablePointsFrom，把返回候选重新标成 Travelable（Boss 已被原版标好，不受影响）。
// B) 回溯后按正常路线再次走到已经访问过的节点（例如第二次进入同一火堆）时，原版
//    RunState.AddVisitedMapCoord 直接返回 false → RunManager.EnterMapCoord 提前 return → NMapScreen.TravelToMapCoord
//    一直把 IsTraveling 留在 true，地图卡死。Prefix 允许将已访问坐标再次加入 VisitedMapCoords
//    （追加重复项 = 与 MapPointHistory 的按访问追加一一对应；当前坐标仍是最后一项），并重置 NextRoomId。
//    地图重算会继续按原版 forward children + 072/073/074 的 extra 选项标 Travelable。
// ============================================================================

[HarmonyPatch(typeof(NMapScreen), "RecalculateTravelability")]
internal static class HextechMapBossRestTravelCompat
{
	private static readonly FieldInfo? MapScreenRunStateField = typeof(NMapScreen).GetField("_runState", BindingFlags.Instance | BindingFlags.NonPublic);
	private static readonly FieldInfo? MapScreenPointsField = typeof(NMapScreen).GetField("_mapPointDictionary", BindingFlags.Instance | BindingFlags.NonPublic);

	[HarmonyPostfix]
	private static void Postfix(NMapScreen __instance)
	{
		try
		{
			if (MapScreenRunStateField?.GetValue(__instance) is not IRunState runState)
			{
				return;
			}

			IReadOnlyList<MapCoord> visited = runState.VisitedMapCoords;
			if (visited.Count == 0)
			{
				return;
			}

			MapCoord current = visited[^1];
			if (current.row != runState.Map.GetRowCount() - 1)
			{
				return;
			}

			MapPoint? point = runState.Map.GetPoint(current);
			if (point == null || point.PointType != MapPointType.RestSite)
			{
				return;
			}

			if (MapScreenPointsField?.GetValue(__instance) is not System.Collections.IDictionary points)
			{
				return;
			}

			foreach (MapPoint candidate in MapTravel.GetTravelablePointsFrom(runState, point))
			{
				if (points.Contains(candidate.coord) && points[candidate.coord] is NMapPoint node)
				{
					node.State = MapPointState.Travelable;
				}
			}
		}
		catch (Exception ex)
		{
			HextechLog.Warn("MapCompat", $"pre-boss rest travelability postfix failed: {ex.GetType().Name}: {ex.Message}");
		}
	}
}

[HarmonyPatch(typeof(RunState), nameof(RunState.AddVisitedMapCoord))]
internal static class HextechMapRevisitCompat
{
	private static readonly FieldInfo? VisitedMapCoordsField = typeof(RunState).GetField("_visitedMapCoords", BindingFlags.Instance | BindingFlags.NonPublic);
	private static readonly PropertyInfo? NextRoomIdProperty = typeof(RunState).GetProperty("NextRoomId", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

	[HarmonyPrefix]
	private static bool Prefix(RunState __instance, MapCoord coord, ref bool __result)
	{
		IReadOnlyList<MapCoord> visited = __instance.VisitedMapCoords;
		if (!visited.Contains(coord) || __instance.CurrentMapCoord == coord)
		{
			// 第一次到访：走原版 AddVisitedMapCoord；就在当前节点：仍按原版返回 false，避免重复进入同一节点。
			return true;
		}

		if (VisitedMapCoordsField?.GetValue(__instance) is not List<MapCoord> list)
		{
			HextechLog.Warn("MapCompat", "AddVisitedMapCoord revisit: _visitedMapCoords field not found; keeping vanilla behavior.");
			return true;
		}

		// 追加而非去重：VisitedMapCoords 按访问顺序与 MapPointHistory 对齐（两者都由 EnterMapPointInternal 追加）；
		// 去重/移到末尾会让历史索引与访问列表错位。CurrentMapCoord 取最后一项，所以仍指向刚到的节点。
		list.Add(coord);
		NextRoomIdProperty?.SetValue(__instance, 0);
		__result = true;
		HextechLog.Info("MapCompat", $"Revisit allowed: coord=({coord.col},{coord.row}) visits={list.Count}");
		return false;
	}
}


/// <summary>
/// round138 兼容性自救：旧存档/旧构建若已把 SecondBossMapPoint 和 BossMapPoint 撞成同一 coord（探索者/极速追杀/宝藏发掘/115
/// 只移 Boss 留下的坏图），在 NMapScreen.SetMap 建节点字典之前把 SecondBoss 下移一行并补 Boss→SecondBoss 边。
/// 修好的新图不会命中（Boss 与 SecondBoss 已分别下移），对无 SecondBoss 的普通图零影响。
/// </summary>
[HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen.SetMap))]
internal static class HextechDoubleBossCoordSelfHealPatch
{
	[HarmonyPrefix]
	private static void Prefix(ActMap map)
	{
		try
		{
			if (map.SecondBossMapPoint is not { } secondBoss) return;
			MapCoord bossCoord = map.BossMapPoint.coord;
			MapCoord secondCoord = secondBoss.coord;
			if (secondCoord.col != bossCoord.col || secondCoord.row != bossCoord.row) return;

			secondCoord.row = bossCoord.row + 1;
			secondBoss.coord = secondCoord;
			if (!map.BossMapPoint.Children.Contains(secondBoss)) map.BossMapPoint.AddChildPoint(secondBoss);
			HextechLog.Warn("Map", $"doubleboss coord collision self-heal at SetMap: secondBoss -> ({secondCoord.col},{secondCoord.row}); boss=({bossCoord.col},{bossCoord.row})");
		}
		catch (Exception ex)
		{
			HextechLog.Warn("Map", $"doubleboss coord self-heal failed: {ex.GetType().Name}: {ex.Message}");
		}
	}
}
