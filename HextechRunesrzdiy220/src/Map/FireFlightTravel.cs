using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;

namespace HextechRunesrzdiy220;

/// <summary>
/// 火堆飞行三件套（072 联谊之火、073 飞翔之火、074 回溯之火）共用的地图附加候选与旅行启用同步。
/// 073 仍走原版 WingedBoots 同款的 <see cref="PackHexRune.ShouldAllowFreeTravel"/> 整行放行；
/// 072/074 没有逐个加点的原版 Hook，在这里把同排/上一排未访问节点并入原版候选：
/// UI 主路径由 map.last-row-travel 在 NMapScreen.RecalculateTravelability 后缀里调用
/// <see cref="CollectTravelableForRest"/> 并设置 NMapPoint.State；是否可点仍完全交给原版 IsTravelEnabled。
/// 注意：MapTravel.GetTravelablePointsFrom 方法体很小，已打补丁的 RecalculateTravelability 包装器会在 JIT 时把它内联，
/// 使挂在它上面的 Harmony 后缀在实机主路径被绕过（round235 三火只有 073 生效的根因）。因此它上面的后缀只作直接调用方兼容，
/// 不能再作为 UI 的唯一依赖。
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

	/// <summary>UI 候选：原版结果（子节点或 073 整行放行）加上本地持有者的 072 同排 / 074 上一排未访问节点，并去重。</summary>
	internal static List<MapPoint> CollectTravelableForRest(IRunState runState, MapPoint currentPoint)
	{
		return AddExtraCandidates(runState, currentPoint, MapTravel.GetTravelablePointsFrom(runState, currentPoint));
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
	/// 兼容直接调用 MapTravel.GetTravelablePointsFrom 的代码（含离线测试/其它模组）。
	/// 实机 NMapScreen.RecalculateTravelability 可能内联本方法而绕过此后缀，UI 候选由 map.last-row-travel 后缀兜底。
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

	/// <summary>休息结束/允许旅行时，按当前休息处节点重新计算一次候选；RecalculateTravelability 后缀会合并额外候选。</summary>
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
