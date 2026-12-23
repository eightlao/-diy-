using MegaCrit.Sts2.Core.Map;

namespace HextechRunesrzdiy180;

/// <summary>位于火堆节点时，你可以选择向后移动一步到未经过的节点</summary>
public sealed partial class RzdiyHex074Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	// 原版 NMapScreen.RecalculateTravelability 通过 MapTravel.GetTravelablePointsFrom 计算可点节点。
	// 火堆节点上把上一行「未经过」的节点并入可移动集合；地图打开时即可直接点选回退。
	// 多人共享地图的票选语义沿用原版：任一人持有该符文即对全队开放这些节点。
	[HarmonyPatch(typeof(MapTravel), nameof(MapTravel.GetTravelablePointsFrom))]
	[PackPatch("rzdiy-hex074.rest-site-backtrack", "回溯之火", Hexes = [typeof(RzdiyHex074Rune)])]
	private static class RestSiteBacktrackPatch
	{
		[HarmonyPostfix]
		private static void Postfix(IRunState runState, MapPoint currentPoint, ref IEnumerable<MapPoint> __result)
		{
			try
			{
				// 仅本地玩家（持有者）看到额外回溯候选；多人投票时各人只看到自己的可走点，
				// 最后由原版 MapSelectionSynchronizer 在所有票中随机选路线（原版语义）。
				Player? localPlayer = MegaCrit.Sts2.Core.Context.LocalContext.GetMe(runState);
				if (currentPoint.PointType != MapPointType.RestSite
					|| currentPoint.coord.row <= 0
					|| localPlayer?.GetRelic<RzdiyHex074Rune>() == null)
				{
					return;
				}

				HashSet<MapCoord> visited = runState.VisitedMapCoords.ToHashSet();
				List<MapPoint> extra = runState.Map.GetPointsInRow(currentPoint.coord.row - 1)
					.Where(point => !visited.Contains(point.coord))
					.ToList();
				if (extra.Count == 0)
				{
					return;
				}

				__result = __result.Concat(extra).Distinct().ToList();
			}
			catch (Exception ex)
			{
				PackLog.Warn("Rzdiy074", $"Rest-site backtrack map patch failed: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}
}
