using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Runs.History;

namespace HextechRunesrzdiy220;

/// <summary>「联谊之火」（通用）：位于休息处节点时，下一步可以左右移动到同一行没去过的节点。</summary>
public sealed class RzdiyHex072Rune : PackHexRune
{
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

			__result =
			[
				.. __result,
				.. runState.Map.GetPointsInRow(currentPoint.coord.row).Where(point => !runState.VisitedMapCoords.Contains(point.coord))
			];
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
