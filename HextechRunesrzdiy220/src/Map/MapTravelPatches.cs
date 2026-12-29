using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using System.Collections;

namespace HextechRunesrzdiy220;

/// <summary>
/// 原版在首领前最后一行直接点亮首领就返回，不再询问其他可去的节点，
/// 联谊之火和回溯之火在这一行因此看不到候选。这里把漏掉的候选补上（候选由 FireFlightTravel 统一追加）。
/// </summary>
[HarmonyPatch(typeof(NMapScreen), "RecalculateTravelability")]
[PackPatch("map.last-row-travel", "联谊之火、飞翔之火、回溯之火", Hexes = [typeof(RzdiyHex072Rune), typeof(RzdiyHex073Rune), typeof(RzdiyHex074Rune)])]
internal static class LastRowTravelPatch
{
	[HarmonyPostfix]
	private static void Postfix(NMapScreen __instance)
	{
		if (VanillaMembers.MapScreenRunState?.GetValue(__instance) is not IRunState { VisitedMapCoords: { Count: > 0 } visited } runState
			|| VanillaMembers.MapScreenPoints?.GetValue(__instance) is not IDictionary nodes)
		{
			return;
		}

		MapCoord current = visited[^1];
		if (current.row != runState.Map.GetRowCount() - 1
			|| runState.Map.GetPoint(current) is not { PointType: MapPointType.RestSite } point)
		{
			return;
		}

		foreach (MapPoint candidate in MapTravel.GetTravelablePointsFrom(runState, point))
		{
			if (nodes[candidate.coord] is NMapPoint node)
			{
				node.State = MapPointState.Travelable;
			}
		}
	}
}

/// <summary>
/// 回溯之火会让玩家再次走到去过的节点。原版把重复到访当成无效移动直接返回，地图界面却停在移动状态，再也点不动。
/// </summary>
/// <remarks>
/// 没有可用的 Hook，只能跳过原方法；只在“去过、但不是当前节点”时接管，其余情况走原版。
/// 坐标按到访次序追加而不去重：真正的到访次数由 VisitedMapCoords 记录；地图历史的行槽同步由 FireFlightHistory 负责。
/// </remarks>
[HarmonyPatch(typeof(RunState), nameof(RunState.AddVisitedMapCoord))]
[PackPatch("map.revisit", "回溯之火", Hexes = [typeof(RzdiyHex074Rune)], CopiesVanillaLogic = true)]
internal static class RevisitPatch
{
	[HarmonyPrefix]
	[HarmonyPriority(Priority.Low)]
	private static bool Prefix(RunState __instance, MapCoord coord, ref bool __result)
	{
		if (!__instance.VisitedMapCoords.Contains(coord)
			|| __instance.CurrentMapCoord == coord
			|| VanillaMembers.NextRoomId == null
			|| VanillaMembers.VisitedMapCoords?.GetValue(__instance) is not List<MapCoord> visited)
		{
			return true;
		}

		visited.Add(coord);
		VanillaMembers.NextRoomId.SetValue(__instance, 0);
		__result = true;
		return false;
	}
}

/// <summary>
/// 修复旧存档：早期版本追加地图行时只移动了第一个首领，两个首领坐标重合，打完第一个就无法前进。
/// 界面建立节点之前把第二个首领下移一行；坐标正常的地图不受影响。
/// </summary>
[HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen.SetMap))]
[PackPatch("map.second-boss-repair", "地图类海克斯：旧存档修复")]
internal static class SecondBossRepairPatch
{
	[HarmonyPrefix]
	private static void Prefix(ActMap map)
	{
		MapPoint boss = map.BossMapPoint;
		if (map.SecondBossMapPoint is not { } secondBoss || !secondBoss.coord.Equals(boss.coord))
		{
			return;
		}

		secondBoss.coord = new MapCoord(boss.coord.col, boss.coord.row + 1);
		if (!boss.Children.Contains(secondBoss))
		{
			boss.AddChildPoint(secondBoss);
		}

		PackLog.Warn(MapAugmentation.LogTag, $"Repaired overlapping boss nodes from an older save: second boss moved to ({secondBoss.coord.col},{secondBoss.coord.row}).");
	}
}
