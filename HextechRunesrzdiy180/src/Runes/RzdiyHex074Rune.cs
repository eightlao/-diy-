using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Map;

namespace HextechRunesrzdiy180;

/// <summary>「回溯之火」（通用）：位于休息处时，下一步可以后退到上一行没去过的节点。</summary>
public sealed class RzdiyHex074Rune : PackHexRune
{
	/// <remarks>
	/// 原版只有“整行放行”的 Hook，没有逐个增加可去节点的 Hook。只改本地持有者看到的候选；
	/// 联机时其他人仍按原路线投票，最后由原版在所有票里随机选一条。
	/// </remarks>
	[HarmonyPatch(typeof(MapTravel), nameof(MapTravel.GetTravelablePointsFrom))]
	[PackPatch("rune.rzdiy-074.rest-site-backtrack", "回溯之火", Hexes = [typeof(RzdiyHex074Rune)])]
	private static class RestSiteBacktrackPatch
	{
		[HarmonyPostfix]
		private static void Postfix(IRunState runState, MapPoint currentPoint, ref IEnumerable<MapPoint> __result)
		{
			if (currentPoint.PointType != MapPointType.RestSite || LocalContext.GetMe(runState)?.GetRelic<RzdiyHex074Rune>() == null)
			{
				return;
			}

			__result =
			[
				.. __result,
				.. runState.Map.GetPointsInRow(currentPoint.coord.row - 1).Where(point => !runState.VisitedMapCoords.Contains(point.coord))
			];
		}
	}
}
