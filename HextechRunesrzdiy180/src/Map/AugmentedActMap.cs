using MegaCrit.Sts2.Core.Map;
using System.Globalization;

namespace HextechRunesrzdiy180;

/// <summary>
/// 地图类海克斯的改图结果。每项改动用一个键登记，同一张图上只做一次，多名玩家持有同一海克斯时不会重复追加。
/// </summary>
internal sealed class AugmentedActMap(ActMap source) : CopiedActMap(source)
{
	private readonly HashSet<string> _appliedKeys = new(StringComparer.Ordinal);

	internal bool HasApplied(string key) => _appliedKeys.Contains(key);

	/// <summary>
	/// 把 <paramref name="count"/> 个普通节点改成 <paramref name="targetType"/>。不增删节点和连线。
	/// 按本局种子抽取，读档或重生成地图时得到同一组节点。
	/// </summary>
	/// <param name="skipThroughOrder">按 <see cref="ActMap.GetAllMapPoints"/> 的顺序，跳过这个下标及之前的节点；-1 表示不跳过。</param>
	internal void ConvertNodes(RunState runState, MapPointType targetType, int count, string key, int skipThroughOrder = -1)
	{
		if (!_appliedKeys.Add(key) || count <= 0)
		{
			return;
		}

		int rows = GetRowCount();
		List<MapPoint> points = skipThroughOrder >= 0
			? GetAllMapPoints().Skip(skipThroughOrder + 1).ToList()
			: Enumerable.Range(0, rows).SelectMany(GetPointsInRow).ToList();
		HashSet<int> usedRows = [];
		int converted = 0;

		// 先尽量分散到不同行（第 0 遍），再允许同一行多个（第 1 遍）；每一遍内逐档放宽候选条件。
		for (int pass = 0; pass < 2 && converted < count; pass++)
		{
			for (int tier = 0; tier < 4 && converted < count; tier++)
			{
				while (converted < count)
				{
					List<MapPoint> candidates = points
						.Where(point => IsConversionCandidate(point, rows, tier) && (pass == 1 || !usedRows.Contains(point.coord.row)))
						.ToList();
					if (candidates.Count == 0)
					{
						break;
					}

					MapPoint pick = candidates[HextechStableRandom.Index(
						runState,
						candidates.Count,
						"rare-treasure-nodes",
						key,
						pass.ToString(CultureInfo.InvariantCulture),
						tier.ToString(CultureInfo.InvariantCulture),
						converted.ToString(CultureInfo.InvariantCulture))];
					pick.PointType = targetType;
					pick.CanBeModified = false;
					usedRows.Add(pick.coord.row);
					converted++;
				}
			}
		}

		PackLog.Info(MapAugmentation.LogTag, $"{key}: converted {converted}/{count} nodes to {targetType}");
	}

	/// <summary>
	/// 在首领前追加 <paramref name="layerCount"/> 整层同类节点。每层与原最后一行一一对应，逐层相连，最后一层接首领。
	/// </summary>
	internal void AppendLayersBeforeBoss(MapPointType type, int layerCount, string key)
	{
		if (!_appliedKeys.Add(key) || layerCount <= 0)
		{
			return;
		}

		List<MapPoint> previous = GetLastRow();
		if (previous.Count == 0)
		{
			return;
		}

		int firstRow = AddRowsBeforeBoss(layerCount);
		for (int layer = 0; layer < layerCount; layer++)
		{
			List<MapPoint> current = [];
			foreach (MapPoint parent in previous)
			{
				MapPoint point = AddFixedPoint(parent.coord.col, firstRow + layer, type);
				ReplaceChild(parent, BossMapPoint, point);
				current.Add(point);
			}

			previous = current;
		}

		foreach (MapPoint point in previous)
		{
			point.AddChildPoint(BossMapPoint);
		}

		PackLog.Info(MapAugmentation.LogTag, $"{key}: appended {layerCount} {type} layer(s) of {previous.Count} before the boss");
	}

	/// <summary>在首领前追加一行，其中 <paramref name="count"/> 个节点各接在一个原末行节点与首领之间，其余路线照旧直达首领。</summary>
	internal void AppendNodesBeforeBoss(MapPointType type, int count, string key)
	{
		if (!_appliedKeys.Add(key) || count <= 0)
		{
			return;
		}

		List<MapPoint> lastRow = GetLastRow();
		List<MapPoint> parents = lastRow.Where(point => point.Children.Contains(BossMapPoint)).ToList();
		if (parents.Count == 0)
		{
			parents = lastRow;
		}

		if (parents.Count == 0)
		{
			return;
		}

		int row = AddRowsBeforeBoss(1);
		int added = 0;
		for (; added < count && parents.Count > 0; added++)
		{
			int index = (int)Math.Round((parents.Count - 1) * ((added + 0.5) / count));
			MapPoint parent = parents[Math.Clamp(index, 0, parents.Count - 1)];
			parents.Remove(parent);
			MapPoint point = AddFixedPoint(parent.coord.col, row, type);
			ReplaceChild(parent, BossMapPoint, point);
			point.AddChildPoint(BossMapPoint);
		}

		PackLog.Info(MapAugmentation.LogTag, $"{key}: appended {added}/{count} {type} node(s) before the boss");
	}

	private bool IsConversionCandidate(MapPoint point, int rows, int tier)
	{
		// 第一、二行和首领前一行保持原样。
		if (point.coord.row < 2 || point.coord.row > rows - 2)
		{
			return false;
		}

		return tier switch
		{
			0 => point.CanBeModified
				&& point.PointType == MapPointType.Monster
				&& !RowHasSpecialPoint(point.coord.row)
				&& !point.parents.Any(IsTreasureOrRest)
				&& !point.Children.Any(IsTreasureOrRest),
			1 => point.CanBeModified && point.PointType == MapPointType.Monster,
			2 => point.CanBeModified && point.PointType is MapPointType.Monster or MapPointType.Unknown,
			_ => point.PointType is MapPointType.Monster or MapPointType.Unknown
		};
	}

	private bool RowHasSpecialPoint(int row)
	{
		return GetPointsInRow(row).Any(static point =>
			point.PointType is MapPointType.Treasure or MapPointType.RestSite or MapPointType.Shop or MapPointType.Elite);
	}

	private static bool IsTreasureOrRest(MapPoint point)
	{
		return point.PointType is MapPointType.Treasure or MapPointType.RestSite;
	}
}
