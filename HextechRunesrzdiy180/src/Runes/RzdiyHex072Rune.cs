using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Runs.History;

namespace HextechRunesrzdiy180;

/// <summary>位于火堆节点时，你可以选择向左右移动</summary>
public sealed partial class RzdiyHex072Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	// 本体没有“局部可走点”的模型 Hook；MapTravel.GetTravelablePointsFrom 决定地图上可点的节点。
	// 位于火堆节点时，把同一行中尚未访问过的其它节点加入可走点（向左右横移）。
	// 横移后 VisitedMapCoords 会有同层两个坐标；对应地，AppendToMapPointHistory 追加的同层旧记录会被移除，
	// 使 MapPointHistory 仍按 row 一一对应，不破坏 GetHistoryEntryFor 等按 row 索引的读法。
	[PackPatch("rzdiy-hex072.sideways-travel", "联谊之火", Hexes = [typeof(RzdiyHex072Rune)])]
	[HarmonyPatch(typeof(MapTravel), nameof(MapTravel.GetTravelablePointsFrom))]
	private static class RzdiyHex072TravelPatch
	{
		[HarmonyPostfix]
		private static void Postfix(IRunState runState, MapPoint currentPoint, ref IEnumerable<MapPoint> __result)
		{
			// 仅本地玩家（持有者）可看到/选择同层横移候选；其他玩家仍只有原版可走点。
			// 多人投票后由原版 MapSelectionSynchronizer 在票中随机选路线。
			Player? localPlayer = MegaCrit.Sts2.Core.Context.LocalContext.GetMe(runState);
			if (currentPoint.PointType != MapPointType.RestSite
				|| localPlayer?.GetRelic<RzdiyHex072Rune>() == null)
			{
				return;
			}

			List<MapPoint> sideways = runState.Map.GetPointsInRow(currentPoint.coord.row)
				.Where(point => point.coord.col != currentPoint.coord.col)
				.Where(point => !runState.VisitedMapCoords.Contains(point.coord))
				.ToList();
			if (sideways.Count > 0)
			{
				__result = __result.Concat(sideways).ToList();
			}
		}
	}

	[PackPatch("rzdiy-hex072.sideways-history", "联谊之火", Hexes = [typeof(RzdiyHex072Rune)])]
	[HarmonyPatch(typeof(RunState), nameof(RunState.AppendToMapPointHistory))]
	private static class RzdiyHex072HistoryPatch
	{
		[HarmonyPostfix]
		private static void Postfix(RunState __instance)
		{
			IReadOnlyList<MapCoord> visited = __instance.VisitedMapCoords;
			if (visited.Count < 2 || visited[^2].row != visited[^1].row)
			{
				return;
			}

			int actIndex = __instance.CurrentActIndex;
			if (actIndex < 0 || actIndex >= __instance.MapPointHistory.Count)
			{
				return;
			}

			int row = visited[^1].row;
			if (__instance.MapPointHistory[actIndex] is List<MapPointHistoryEntry> history && history.Count > row + 1)
			{
				// 刚追加的是同层第二个节点：删掉同层旧记录（索引 row），后一条前移回 row，历史仍与行号一一对应。
				history.RemoveAt(row);
			}
		}
	}
}
