using MegaCrit.Sts2.Core.Map;

namespace HextechRunesrzdiy180;

/// <summary>「悬赏令」（通用）：每幕随机标记 7 处普通敌人或精英；在标记处取胜后获得 200 金币。</summary>
public sealed class RzdiyHex069Rune : PackHexRune
{
	private const int MarkCount = 7;
	private const int VictoryGold = 200;

	// 地图标记不进存档，读档时会按同一种子重新标记全部 7 处，所以要记下本幕已经领过的坐标。
	// 第一幕的索引是 0：用 AlwaysSave 同时保存 0 与初值 -1；不能用 SaveIfNotPropertyDefault，
	// 它 new 遗物取属性默认值时会触发 ModelDb 同 ID 重复注册异常。
	[SavedProperty(SerializationCondition.AlwaysSave)]
	public int SavedBountyActIndex { get; set; } = -1;

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	private int[] SavedBountyClaimedCols { get; set; } = [];

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	private int[] SavedBountyClaimedRows { get; set; } = [];

	public override Task AfterObtained()
	{
		MarkEnemies(Owner.RunState.Map, Owner.RunState.CurrentActIndex);
		return Task.CompletedTask;
	}

	// 要标记传入的地图：原版等这个 Hook 结束才替换 RunState.Map，此时那里还是上一幕的地图。
	public override Task AfterMapGenerated(ActMap map, int actIndex)
	{
		MarkEnemies(map, actIndex);
		return Task.CompletedTask;
	}

	public override async Task AfterCombatVictory(CombatRoom room)
	{
		if (Owner.Creature.IsDead
			|| Owner.RunState.CurrentMapPoint is not { } point
			|| !point.Quests.Contains(this))
		{
			return;
		}

		point.RemoveQuest(this);
		if (!IsMarkable(point))
		{
			// 标记之后节点类型可能被其他海克斯改掉。
			return;
		}

		SavedBountyClaimedCols = [.. SavedBountyClaimedCols, point.coord.col];
		SavedBountyClaimedRows = [.. SavedBountyClaimedRows, point.coord.row];
		Flash();
		await PlayerCmd.GainGold(VictoryGold, Owner);
	}

	/// <summary>重建整张地图的悬赏标记。标记与持有者无关，多名持有者看到同样的 7 处，各自领取。</summary>
	private void MarkEnemies(ActMap map, int actIndex)
	{
		RunState runState = (RunState)Owner.RunState;
		List<RzdiyHex069Rune> holders = runState.Players
			.Select(static player => player.GetRelic<RzdiyHex069Rune>())
			.OfType<RzdiyHex069Rune>()
			.ToList();
		foreach (RzdiyHex069Rune holder in holders)
		{
			holder.ForgetClaimsFromOtherActs(actIndex);
		}

		// 从旧地图复制来的节点会带着旧标记。
		foreach (MapPoint point in map.GetAllMapPoints())
		{
			foreach (RzdiyHex069Rune stale in point.Quests.OfType<RzdiyHex069Rune>().ToList())
			{
				point.RemoveQuest(stale);
			}
		}

		List<MapPoint> marked = PickMarkedPoints(runState, map, actIndex);
		foreach (RzdiyHex069Rune holder in holders)
		{
			foreach (MapPoint point in marked.Where(point => !holder.HasClaimed(point.coord)))
			{
				point.AddQuest(holder);
			}
		}
	}

	private static List<MapPoint> PickMarkedPoints(RunState runState, ActMap map, int actIndex)
	{
		List<MapPoint> pool = map.GetAllMapPoints()
			.Where(IsMarkable)
			.OrderBy(static point => point.coord.row)
			.ThenBy(static point => point.coord.col)
			.ToList();
		List<MapPoint> marked = [];
		for (int i = 0; i < MarkCount && pool.Count > 0; i++)
		{
			int index = HextechStableRandom.IndexFromRawParts(
				pool.Count,
				runState.Rng.StringSeed,
				"rdiy-hex069-mark",
				actIndex.ToString(),
				i.ToString());
			marked.Add(pool[index]);
			pool.RemoveAt(index);
		}

		return marked;
	}

	private static bool IsMarkable(MapPoint point)
	{
		return point.PointType is MapPointType.Monster or MapPointType.Elite;
	}

	private void ForgetClaimsFromOtherActs(int actIndex)
	{
		if (SavedBountyActIndex != actIndex)
		{
			SavedBountyActIndex = actIndex;
			SavedBountyClaimedCols = [];
			SavedBountyClaimedRows = [];
		}
	}

	private bool HasClaimed(MapCoord coord)
	{
		return SavedBountyClaimedCols.Zip(SavedBountyClaimedRows).Contains((coord.col, coord.row));
	}
}
