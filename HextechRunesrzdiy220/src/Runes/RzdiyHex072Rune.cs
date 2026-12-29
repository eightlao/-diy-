using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Runs.History;

namespace HextechRunesrzdiy220;

/// <summary>「联谊之火」（通用）：位于休息处节点时，下一步可以左右移动到同一行没去过的节点。</summary>
public sealed class RzdiyHex072Rune : PackHexRune
{
	/// <summary>休息处地图未完成时，只放行本地持有者的同排未访问候选；同排候选的 State 已由原版重算流程置为 Travelable。</summary>
	internal static bool IsPreviewSidewaysCandidate(MapPoint point, MapPoint current, IReadOnlyList<MapCoord> visited, bool travelEnabled, bool isTraveling, bool localOwner)
	{
		if (travelEnabled || isTraveling || !localOwner)
		{
			return false;
		}

		return current.PointType == MapPointType.RestSite
			&& point.coord.row == current.coord.row
			&& !visited.Contains(point.coord);
	}

	/// <remarks>
	/// 原版只有“整行放行”的 Hook，没有逐个增加可去节点的 Hook。只改本地持有者看到的候选；
	/// 联机时其他人仍按原路线投票，最后由原版在所有票里随机选一条。
	/// </remarks>
	[HarmonyPatch(typeof(MapTravel), nameof(MapTravel.GetTravelablePointsFrom))]
	[PackPatch("rune.rzdiy-072.sideways-travel", "联谊之火", Hexes = [typeof(RzdiyHex072Rune)])]
	private static class SidewaysTravelPatch
	{
		[HarmonyPostfix]
		private static void Postfix(IRunState runState, MapPoint currentPoint, ref IEnumerable<MapPoint> __result)
		{
			if (currentPoint.PointType != MapPointType.RestSite || LocalContext.GetMe(runState)?.GetRelic<RzdiyHex072Rune>() == null)
			{
				return;
			}

			List<MapPoint> candidates = [.. __result];
			int baseCount = candidates.Count;
			HashSet<MapPoint> seen = [.. candidates];
			foreach (MapPoint point in runState.Map.GetPointsInRow(currentPoint.coord.row))
			{
				if (!runState.VisitedMapCoords.Contains(point.coord) && seen.Add(point))
				{
					candidates.Add(point);
				}
			}

			if (candidates.Count == baseCount)
			{
				return;
			}

			__result = candidates;
			PackLog.Info(MapAugmentation.LogTag, $"072: added {candidates.Count - baseCount} sideways candidate(s) on row {currentPoint.coord.row}.");
		}
	}

	/// <remarks>
	/// 原版在休息处未选完选项时把 IsTravelEnabled 设为 false，地图只能看；072 的候选虽已标为 Travelable，
	/// 仍会被 NMapPoint.IsTravelable 拦下。这里只放行同排未访问候选，让玩家可以直接侧移离开休息处；
	/// 退出房间时 RestSiteRoom.Exit 会调用 BeforeLocalRestSiteExited 跳过剩余休息选项，不会卡住房间。
	/// </remarks>
	[HarmonyPatch(typeof(NMapPoint), "get_IsTravelable")]
	[PackPatch("rune.rzdiy-072.rest-site-preview", "联谊之火：休息处完成前也可直接侧移", Hexes = [typeof(RzdiyHex072Rune)])]
	private static class RestSitePreviewPatch
	{
		[HarmonyPostfix]
		private static void Postfix(NMapPoint __instance, ref bool __result)
		{
			if (__result || __instance.State != MapPointState.Travelable)
			{
				return;
			}

			if (VanillaMembers.MapPointScreen?.GetValue(__instance) is not NMapScreen screen
				|| VanillaMembers.MapPointRunState?.GetValue(__instance) is not IRunState runState
				|| runState.CurrentMapCoord is not { } currentCoord
				|| runState.Map.GetPoint(currentCoord) is not { } currentPoint)
			{
				return;
			}

			if (!Hook.ShouldProceedToNextMapPoint(runState))
			{
				return;
			}

			bool localOwner = LocalContext.GetMe(runState)?.GetRelic<RzdiyHex072Rune>() != null;
			if (!IsPreviewSidewaysCandidate(__instance.Point, currentPoint, runState.VisitedMapCoords, screen.IsTravelEnabled, screen.IsTraveling, localOwner))
			{
				return;
			}

			__result = true;
		}
	}

	/// <remarks>
	/// 原版按“一行一条”用行号查地图历史，横移会让同一行多出一条，之后每一行都查到前一行的记录。
	/// 因此横移离开的那个休息处不保留记录。只在有人持有本海克斯、且离开的是休息处时才算横移。
	/// </remarks>
	[HarmonyPatch(typeof(RunState), nameof(RunState.AppendToMapPointHistory))]
	[PackPatch("rune.rzdiy-072.sideways-history", "联谊之火", Hexes = [typeof(RzdiyHex072Rune)])]
	private static class SidewaysHistoryPatch
	{
		[HarmonyPostfix]
		private static void Postfix(RunState __instance)
		{
			if (__instance.VisitedMapCoords is [.., var previous, var current]
				&& previous.row == current.row
				&& __instance.Players.Any(static player => player.GetRelic<RzdiyHex072Rune>() != null)
				&& __instance.MapPointHistory[__instance.CurrentActIndex] is List<MapPointHistoryEntry> { Count: >= 2 } history
				&& history[^2].MapPointType == MapPointType.RestSite)
			{
				history.RemoveAt(history.Count - 2);
			}
		}
	}
}
