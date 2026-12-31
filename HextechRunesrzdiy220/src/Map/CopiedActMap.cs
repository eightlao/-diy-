using MegaCrit.Sts2.Core.Map;

namespace HextechRunesrzdiy220;

/// <summary>
/// 一张已生成地图的可改副本：节点、连线、任务标记全部复制，之后只在首领前追加新行。
/// 既有节点的坐标从不改动，因此访问记录和历史仍然对得上。
/// </summary>
internal abstract class CopiedActMap : ActMap
{
	private MapPoint?[,] _grid;

	private MapPoint? _secondBoss;

	protected CopiedActMap(ActMap source)
	{
		int columns = source.GetColumnCount();
		int rows = source.GetRowCount();
		_grid = new MapPoint?[columns, rows];

		HashSet<MapPoint> gridPoints = source.GetAllMapPoints().ToHashSet();
		List<MapPoint> points = CollectPoints(source);
		Dictionary<MapPoint, MapPoint> copies = new();
		foreach (MapPoint point in points)
		{
			MapPoint copy = new(point.coord.col, point.coord.row)
			{
				PointType = point.PointType,
				CanBeModified = point.CanBeModified
			};
			copies[point] = copy;
			if (gridPoints.Contains(point)
				&& point.coord.col >= 0 && point.coord.col < columns
				&& point.coord.row >= 0 && point.coord.row < rows)
			{
				_grid[point.coord.col, point.coord.row] = copy;
			}
		}

		foreach (MapPoint point in points)
		{
			MapPoint copy = copies[point];
			foreach (MapPoint child in point.Children)
			{
				if (copies.TryGetValue(child, out MapPoint? copiedChild))
				{
					copy.AddChildPoint(copiedChild);
				}
			}

			foreach (AbstractModel quest in point.Quests)
			{
				copy.AddQuest(quest);
			}
		}

		foreach (MapPoint point in source.startMapPoints)
		{
			startMapPoints.Add(copies[point]);
		}

		StartingMapPoint = copies[source.StartingMapPoint];
		BossMapPoint = copies[source.BossMapPoint];
		_secondBoss = source.SecondBossMapPoint == null ? null : copies[source.SecondBossMapPoint];
	}

	public override MapPoint BossMapPoint { get; }

	public override MapPoint StartingMapPoint { get; }

	public override MapPoint? SecondBossMapPoint => _secondBoss;

	protected override MapPoint?[,] Grid => _grid;

	/// <summary>在首领后追加第二个首领（A10 双首领）并连上首领→第二首领。只应在复制一张单首领图后调用。</summary>
	protected void AppendSecondBoss()
	{
		if (_secondBoss != null)
		{
			return;
		}

		MapPoint secondBoss = new(BossMapPoint.coord.col, BossMapPoint.coord.row + 1)
		{
			PointType = MapPointType.Boss
		};
		_secondBoss = secondBoss;
		BossMapPoint.AddChildPoint(secondBoss);
	}

	/// <summary>最后一行（首领前一行）的节点，从左到右。</summary>
	protected List<MapPoint> GetLastRow()
	{
		return GetPointsInRow(GetRowCount() - 1).OrderBy(static point => point.coord.col).ToList();
	}

	/// <summary>在首领前加 <paramref name="count"/> 个空行，返回第一个新行的行号。</summary>
	protected int AddRowsBeforeBoss(int count)
	{
		int columns = GetColumnCount();
		int oldRows = GetRowCount();
		MapPoint?[,] grid = new MapPoint?[columns, oldRows + count];
		for (int row = 0; row < oldRows; row++)
		{
			for (int column = 0; column < columns; column++)
			{
				grid[column, row] = _grid[column, row];
			}
		}

		_grid = grid;
		BossMapPoint.coord = new MapCoord(BossMapPoint.coord.col, oldRows + count);
		if (SecondBossMapPoint is { } secondBoss)
		{
			// 第二个首领必须一起下移：两者坐标相同时，进入第二个首领会被当成重复到访，地图就此卡住。
			secondBoss.coord = new MapCoord(secondBoss.coord.col, secondBoss.coord.row + count);
		}

		return oldRows;
	}

	protected MapPoint AddFixedPoint(int column, int row, MapPointType type)
	{
		MapPoint point = new(column, row)
		{
			PointType = type,
			CanBeModified = false
		};
		_grid[column, row] = point;
		return point;
	}

	protected static void ReplaceChild(MapPoint parent, MapPoint oldChild, MapPoint newChild)
	{
		if (parent.Children.Contains(oldChild))
		{
			parent.RemoveChildPoint(oldChild);
		}

		parent.AddChildPoint(newChild);
	}

	// 起点和首领不在网格里，沿连线才能走到。
	private static List<MapPoint> CollectPoints(ActMap source)
	{
		List<MapPoint> points = [];
		HashSet<MapPoint> seen = [];
		void Visit(MapPoint point)
		{
			if (!seen.Add(point))
			{
				return;
			}

			points.Add(point);
			foreach (MapPoint child in point.Children)
			{
				Visit(child);
			}

			foreach (MapPoint parent in point.parents)
			{
				Visit(parent);
			}
		}

		foreach (MapPoint point in source.GetAllMapPoints())
		{
			Visit(point);
		}

		Visit(source.StartingMapPoint);
		Visit(source.BossMapPoint);
		if (source.SecondBossMapPoint is { } secondBoss)
		{
			Visit(secondBoss);
		}

		foreach (MapPoint point in source.startMapPoints)
		{
			Visit(point);
		}

		return points;
	}
}