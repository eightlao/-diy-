using MegaCrit.Sts2.Core.Map;

namespace HextechRunesrzdiy180;

internal sealed class RzdiyExtraShopActMap : ActMap
{
	private MapPoint?[,] _grid;
	private readonly MapPoint _boss;
	private readonly MapPoint _start;
	private readonly MapPoint? _secondBoss;
	private readonly HextechNodeActMap? _innerNodeMap;

	internal MapPoint? CreatedShopPoint { get; private set; }

	// 会员卡可能包在极速追杀/宝藏发掘的 HextechNodeActMap 外面；保留原包装器，
	// 让地图刷新 IsFullyApplied 能回查 rare/rapid/explorer 已应用状态，避免重复重启地图。
	internal bool HasAppliedFromNode(string key) => _innerNodeMap?.HasApplied(key) == true;

	internal RzdiyExtraShopActMap(ActMap inner)
	{
		_innerNodeMap = inner as HextechNodeActMap;
		int cols = inner.GetColumnCount();
		int rows = inner.GetRowCount();
		_grid = new MapPoint?[cols, rows];

		HashSet<MapPoint> gridPoints = inner.GetAllMapPoints().ToHashSet();
		List<MapPoint> allPoints = [];
		HashSet<MapPoint> seen = [];
		void Visit(MapPoint point)
		{
			if (!seen.Add(point))
			{
				return;
			}

			allPoints.Add(point);
			foreach (MapPoint child in point.Children) Visit(child);
			foreach (MapPoint parent in point.parents) Visit(parent);
		}

		foreach (MapPoint point in inner.GetAllMapPoints()) Visit(point);
		Visit(inner.StartingMapPoint);
		Visit(inner.BossMapPoint);
		if (inner.SecondBossMapPoint != null) Visit(inner.SecondBossMapPoint);
		foreach (MapPoint point in inner.startMapPoints) Visit(point);

		Dictionary<MapPoint, MapPoint> copies = new();
		foreach (MapPoint point in allPoints)
		{
			MapPoint copy = new(point.coord.col, point.coord.row)
			{
				PointType = point.PointType,
				CanBeModified = point.CanBeModified
			};
			copies[point] = copy;
			if (gridPoints.Contains(point)
				&& point.coord.col >= 0 && point.coord.col < cols
				&& point.coord.row >= 0 && point.coord.row < rows)
			{
				_grid[point.coord.col, point.coord.row] = copy;
			}
		}

		foreach (MapPoint point in allPoints)
		{
			MapPoint copy = copies[point];
			foreach (MapPoint child in point.Children)
			{
				if (copies.TryGetValue(child, out MapPoint? copiedChild))
				{
					copy.AddChildPoint(copiedChild);
				}
			}

			foreach (AbstractModel quest in point.Quests) copy.AddQuest(quest);
		}

		foreach (MapPoint point in inner.startMapPoints) startMapPoints.Add(copies[point]);
		_start = copies[inner.StartingMapPoint];
		_boss = copies[inner.BossMapPoint];
		_secondBoss = inner.SecondBossMapPoint == null ? null : copies[inner.SecondBossMapPoint];
	}

	public override MapPoint BossMapPoint => _boss;

	public override MapPoint StartingMapPoint => _start;

	public override MapPoint? SecondBossMapPoint => _secondBoss;

	protected override MapPoint?[,] Grid => _grid;

	internal bool AppendShopBeforeBoss(AbstractModel marker)
	{
		int cols = GetColumnCount();
		int oldRows = GetRowCount();
		if (oldRows <= 1)
		{
			return false;
		}

		List<MapPoint> lastRow = GetPointsInRow(oldRows - 1).OrderBy(static p => p.coord.col).ToList();
		List<MapPoint> parents = lastRow.Where(p => p.Children.Contains(_boss)).ToList();
		if (parents.Count == 0)
		{
			return false;
		}

		MapPoint?[,] newGrid = new MapPoint?[cols, oldRows + 1];
		for (int r = 0; r < oldRows; r++)
		{
			for (int c = 0; c < cols; c++) newGrid[c, r] = _grid[c, r];
		}

		MapPoint parent = parents[parents.Count / 2];
		MapPoint node = new(parent.coord.col, oldRows)
		{
			PointType = MapPointType.Shop,
			CanBeModified = false
		};
		newGrid[parent.coord.col, oldRows] = node;
		foreach (MapPoint p in parents) p.AddChildPoint(node);
		node.AddChildPoint(_boss);
		node.AddQuest(marker);
		CreatedShopPoint = node;
		_grid = newGrid;

		MapCoord bossCoord = _boss.coord;
		bossCoord.row = oldRows + 1;
		_boss.coord = bossCoord;
		// round138：双 Boss 时 SecondBoss 也下移 1 行（与 boss 的 coord 不能相撞，见 HextechMapAugmentation 的修复）。
		if (_secondBoss != null)
		{
			MapCoord secondCoord = _secondBoss.coord;
			secondCoord.row += 1;
			_secondBoss.coord = secondCoord;
		}
		return true;
	}
}
