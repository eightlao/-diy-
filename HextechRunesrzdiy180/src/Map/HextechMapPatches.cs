using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;

namespace HextechRunesrzdiy180;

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
			PackLog.Warn("MapCompat", $"pre-boss rest travelability postfix failed: {ex.GetType().Name}: {ex.Message}");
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
			PackLog.Warn("MapCompat", "AddVisitedMapCoord revisit: _visitedMapCoords field not found; keeping vanilla behavior.");
			return true;
		}

		// 追加而非去重：VisitedMapCoords 按访问顺序与 MapPointHistory 对齐（两者都由 EnterMapPointInternal 追加）；
		// 去重/移到末尾会让历史索引与访问列表错位。CurrentMapCoord 取最后一项，所以仍指向刚到的节点。
		list.Add(coord);
		NextRoomIdProperty?.SetValue(__instance, 0);
		__result = true;
		PackLog.Info("MapCompat", $"Revisit allowed: coord=({coord.col},{coord.row}) visits={list.Count}");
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
			PackLog.Warn("Map", $"doubleboss coord collision self-heal at SetMap: secondBoss -> ({secondCoord.col},{secondCoord.row}); boss=({bossCoord.col},{bossCoord.row})");
		}
		catch (Exception ex)
		{
			PackLog.Warn("Map", $"doubleboss coord self-heal failed: {ex.GetType().Name}: {ex.Message}");
		}
	}
}
