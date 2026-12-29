using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;

namespace HextechRunesrzdiy220;

/// <summary>
/// 火堆飞行三件套（072 联谊之火、073 飞翔之火、074 回溯之火）共用的地图附加候选与旅行启用同步。
/// 073 仍走原版 WingedBoots 同款的 <see cref="PackHexRune.ShouldAllowFreeTravel"/> 整行放行；
/// 072/074 没有逐个加点的原版 Hook，在这里统一挂到 MapTravel.GetTravelablePointsFrom 后缀，
/// 与前方路径在同一次 RecalculateTravelability 中标记为 Travelable；是否可点完全交给原版 IsTravelEnabled。
/// </summary>
internal static class FireFlightTravel
{
	internal static bool AnyHolder(IRunState runState)
	{
		return runState.Players.Any(static player => player.GetRelic<RzdiyHex072Rune>() != null
			|| player.GetRelic<RzdiyHex073Rune>() != null
			|| player.GetRelic<RzdiyHex074Rune>() != null);
	}

	/// <summary>在原始候选（含原版子节点 / 073 整行放行）后追加本地持有者的 072 同排与 074 上一排未访问节点，并去重。</summary>
	internal static List<MapPoint> AddExtraCandidates(IRunState runState, MapPoint currentPoint, IEnumerable<MapPoint> baseCandidates)
	{
		List<MapPoint> result = [.. baseCandidates];
		if (currentPoint.PointType != MapPointType.RestSite)
		{
			return result;
		}

		Player? local = LocalContext.GetMe(runState);
		if (local == null)
		{
			return result;
		}

		HashSet<MapPoint> seen = [.. result];
		int before = result.Count;
		if (local.GetRelic<RzdiyHex072Rune>() != null)
		{
			AddUnvisitedRow(runState.Map, runState.VisitedMapCoords, currentPoint.coord.row, seen, result);
		}

		if (local.GetRelic<RzdiyHex074Rune>() != null)
		{
			AddUnvisitedRow(runState.Map, runState.VisitedMapCoords, currentPoint.coord.row - 1, seen, result);
		}

		if (result.Count > before)
		{
			PackLog.Info(MapAugmentation.LogTag, $"fire-flight: added {result.Count - before} extra candidate(s) from row {currentPoint.coord.row}.");
		}

		return result;
	}

	internal static void AddUnvisitedRow(ActMap map, IReadOnlyList<MapCoord> visited, int row, HashSet<MapPoint> seen, List<MapPoint> result)
	{
		if (row < 0)
		{
			return;
		}

		foreach (MapPoint point in map.GetPointsInRow(row))
		{
			if (!visited.Contains(point.coord) && seen.Add(point))
			{
				result.Add(point);
			}
		}
	}

	/// <summary>
	/// 072/074 的额外候选只在原版 MapTravel 结果上追加，不跳过、不强制可点：
	/// 休息处预览时与前方路径一样 State=Travelable 但 IsTravelEnabled=false；
	/// 休息结束 SetTravelEnabled(true) 后再同步重算一次，确保无论玩家何时开/关地图，结束时都拿到最新候选。
	/// </summary>
	[HarmonyPatch(typeof(MapTravel), nameof(MapTravel.GetTravelablePointsFrom))]
	[PackPatch("map.fire-flight.extra-travel", "联谊之火、回溯之火：休息处额外可去节点", Hexes = [typeof(RzdiyHex072Rune), typeof(RzdiyHex074Rune)])]
	private static class ExtraTravelPatch
	{
		[HarmonyPostfix]
		private static void Postfix(IRunState runState, MapPoint currentPoint, ref IEnumerable<MapPoint> __result)
		{
			__result = AddExtraCandidates(runState, currentPoint, __result);
		}
	}

	/// <summary>休息结束/允许旅行时，按当前休息处节点重新计算一次候选，修复预览态遗留的陈旧 State。</summary>
	[HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen.SetTravelEnabled))]
	[PackPatch("map.fire-flight.enable-recalculate", "火堆飞行：允许旅行时同步重算", Hexes = [typeof(RzdiyHex072Rune), typeof(RzdiyHex073Rune), typeof(RzdiyHex074Rune)])]
	private static class EnableRecalculatePatch
	{
		[HarmonyPostfix]
		private static void Postfix(NMapScreen __instance, bool enabled)
		{
			if (!enabled || !__instance.IsTravelEnabled || __instance.IsTraveling)
			{
				return;
			}

			if (VanillaMembers.MapScreenRunState?.GetValue(__instance) is not IRunState runState
				|| runState.CurrentMapPoint?.PointType != MapPointType.RestSite
				|| !AnyHolder(runState)
				|| VanillaMembers.MapScreenPoints?.GetValue(__instance) is not System.Collections.IDictionary { Count: > 0 }
				|| VanillaMembers.MapScreenRecalculateTravelability == null)
			{
				return;
			}

			VanillaMembers.MapScreenRecalculateTravelability.Invoke(__instance, null);
		}
	}
}
