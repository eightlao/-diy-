using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using System.Collections;

namespace HextechRunesrzdiy220;

/// <summary>
/// 火堆飞行的 UI 候选同步：在 NMapScreen.RecalculateTravelability 之后，把 072 同排、074 上一排未访问节点
/// 与前方路径/073 整行放行的结果一起标成 Travelable（去重）。
/// 注意：不能只挂 MapTravel.GetTravelablePointsFrom——该方法体很小，实机会被 JIT 内联进 RecalculateTravelability，
/// 导致 Harmony 后缀完全不执行（round235 三火只生效 073 的根因）；所以 UI 路径必须在本方法里再合并一次。
/// 最后一行首领前原版会提前返回、不询问其他节点，也由这里一并补上。
/// </summary>
[HarmonyPatch(typeof(NMapScreen), "RecalculateTravelability")]
[PackPatch("map.last-row-travel", "联谊之火、飞翔之火、回溯之火", Hexes = [typeof(RzdiyHex072Rune), typeof(RzdiyHex073Rune), typeof(RzdiyHex074Rune)])]
internal static class LastRowTravelPatch
{
	[HarmonyPostfix]
	private static void Postfix(NMapScreen __instance)
	{
		if (VanillaMembers.MapScreenRunState?.GetValue(__instance) is not IRunState { CurrentMapPoint: { PointType: MapPointType.RestSite } point } runState
			|| VanillaMembers.MapScreenPoints?.GetValue(__instance) is not IDictionary nodes
			|| !FireFlightTravel.AnyHolder(runState))
		{
			return;
		}

		foreach (MapPoint candidate in FireFlightTravel.CollectTravelableForRest(runState, point))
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
