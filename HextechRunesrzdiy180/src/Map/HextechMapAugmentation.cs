using MegaCrit.Sts2.Core.Map;

namespace HextechRunesrzdiy180;

internal static class HextechMapAugmentation
{
	internal static ActMap Apply(IRunState runState, ActMap map, int actIndex)
	{
		if (map is not (StandardActMap or SpoilsActMap)) return map;
		bool isSpoils = map is SpoilsActMap;
		bool hasRareTreasure = runState.Players.Any(static p => p.GetRelic<RareTreasureRune>() != null);
		bool hasRapidHunt = runState.Players.Any(static p => p.GetRelic<RapidHuntRune>() != null);
		bool hasExplorer = runState.Players.Any(static p => p.GetRelic<ExplorerRune>() != null);
		if (!hasRareTreasure && !hasRapidHunt && !hasExplorer) return map;

		int spoilsMinOrder = -1;
		if (isSpoils)
		{
			// 藏宝图 SpoilsActMap 的 SpoilsCoord 由 SpoilsMap.ModifyGeneratedMapLate 用“第一个 Treasure”认。
			// 只改中央宝箱之后列优先顺序的节点，保证它仍是第一个 Treasure（读档/ModifyGeneratedMapLate 都安全）。
			spoilsMinOrder = map.GetAllMapPoints().ToList().FindIndex(static p => p.PointType == MapPointType.Treasure);
		}

		HextechNodeActMap wrapper = new(map);
		if (hasRareTreasure)
		{
			if (isSpoils && spoilsMinOrder < 0)
			{
				PackLog.Warn("Map", "SpoilsActMap has no center Treasure; skipping rare-treasure conversion to preserve 藏宝图.");
			}
			else
			{
				wrapper.ConvertNodes(runState, MapPointType.Treasure, 18, "rare-treasure", spoilsMinOrder);
			}
		}
		if (hasRapidHunt) wrapper.AppendEliteLayersBeforeBoss(2, "rapid-hunt");
		if (hasExplorer) wrapper.AppendNodesBeforeBoss(MapPointType.Unknown, 2, "explorer");
		return wrapper;
	}

	internal static bool HasAnyMapRune(IRunState runState)
	{
		return runState.Players.Any(static p =>
			p.GetRelic<RareTreasureRune>() != null
			|| p.GetRelic<RapidHuntRune>() != null
			|| p.GetRelic<ExplorerRune>() != null);
	}

	/// <summary>海克斯选择发生在当幕地图生成之后；选到地图类海克斯且尚未离开出生点时，同 seed 重生成本幕地图。</summary>
	internal static async Task RefreshCurrentActMapIfNeededAsync(RunState runState, int actIndex)
	{
		try
		{
			if (actIndex != runState.CurrentActIndex) return;
			// 藏宝图 SpoilsActMap 也可用同 seed 重生（生成后会再次由 SpoilsMap.ModifyGeneratedMap 产出同样特殊图）。
			if (runState.Map is not (StandardActMap or HextechNodeActMap or SpoilsActMap or RzdiyExtraShopActMap)) return;
			if (!HasAnyMapRune(runState)) return;
			if ((runState.Map is HextechNodeActMap || runState.Map is RzdiyExtraShopActMap)
				&& IsFullyApplied(runState.Map, runState)) return;
			if (runState.VisitedMapCoords.Any(static c => c.row > 0)) return;
			if (runState.CurrentMapCoord is { } coord && coord.row > 0) return;

			PackLog.Info("Mayhem", $"Map rune chosen in act {actIndex}; regenerating current act map");
			await RunManager.Instance.GenerateMap();
		}
		catch (Exception ex)
		{
			PackLog.Warn("Mayhem", $"Map rune current-act regeneration skipped: {ex.GetType().Name}: {ex.Message}");
		}
	}

	private static bool IsFullyApplied(ActMap map, IRunState runState)
	{
		bool HasApplied(string key) => map switch
		{
			HextechNodeActMap nodeMap => nodeMap.HasApplied(key),
			RzdiyExtraShopActMap extraShopMap => extraShopMap.HasAppliedFromNode(key),
			_ => false
		};
		if (runState.Players.Any(static p => p.GetRelic<RareTreasureRune>() != null) && !HasApplied("rare-treasure")) return false;
		if (runState.Players.Any(static p => p.GetRelic<RapidHuntRune>() != null) && !HasApplied("rapid-hunt")) return false;
		if (runState.Players.Any(static p => p.GetRelic<ExplorerRune>() != null) && !HasApplied("explorer")) return false;
		return true;
	}
}
