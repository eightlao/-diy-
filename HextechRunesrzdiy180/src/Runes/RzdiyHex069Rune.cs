using MegaCrit.Sts2.Core.Map;

namespace HextechRunesrzdiy180;

/// <summary>每幕将随机标记7处敌人，胜利后将获得200金币。</summary>
public sealed partial class RzdiyHex069Rune : RzdiyHexBatchRune
{
	private const int MarkCount = 7;
	private const int VictoryGold = 200;

	// 2026-12-22 round123：存档已领悬赏坐标。Quest 不进 SerializableMapPoint → 读档后
	// AfterMapGenerated 会把本幕 7 个标记重新加上（已领的也会复活星标）；改存 act+已领坐标，
	// 仅保留未领悬赏标记，并清掉跨层/抄来的旧标签。
	// round156 同 025：int 默认值是 0，-1 是属性初始值。SaveIfNotTypeDefault 会漏掉 ActIndex=0；
	// 改用 SaveIfNotPropertyDefault，0 也进入序列化，避免两端保存字段状态不同步。
	[SavedProperty(SerializationCondition.SaveIfNotPropertyDefault)]
	public int SavedBountyActIndex { get; set; } = -1;

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	private int[] SavedBountyClaimedCols { get; set; } = Array.Empty<int>();

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	private int[] SavedBountyClaimedRows { get; set; } = Array.Empty<int>();

	protected override bool IsRoleAllowed(Player player) => true;

	public override Task AfterObtained()
	{
		MarkCurrentActEnemies(Owner, Owner.RunState.CurrentActIndex, Owner.RunState.Map);
		return Task.CompletedTask;
	}

	public override Task AfterMapGenerated(ActMap map, int actIndex)
	{
		// 必须用回调传入的最终 map：GenerateMap 要等本回调结束后才把 State.Map 换成新图；
		// 旧写法读 runState.Map 会一直标到上一幕的旧图，导致悬赏令只有第一幕生效。
		// 此回调在 ModifyGeneratedMap / ModifyGeneratedMapLate（含藏宝图 SpoilsActMap 替换）之后，
		// 所以藏宝图、稀世珍宝、极速追杀、探索者、062/115 改完的新图都按最终节点标记。
		MarkCurrentActEnemies(Owner, actIndex, map);
		return Task.CompletedTask;
	}

	private void ResetClaimedForAct(int actIndex)
	{
		if (SavedBountyActIndex == actIndex) return;
		SavedBountyActIndex = actIndex;
		SavedBountyClaimedCols = Array.Empty<int>();
		SavedBountyClaimedRows = Array.Empty<int>();
	}

	private bool HasBountyClaimed(MapCoord coord)
	{
		int n = Math.Min(SavedBountyClaimedCols.Length, SavedBountyClaimedRows.Length);
		for (int i = 0; i < n; i++)
		{
			if (SavedBountyClaimedCols[i] == coord.col && SavedBountyClaimedRows[i] == coord.row) return true;
		}
		return false;
	}

	private void MarkBountyClaimed(MapCoord coord)
	{
		if (HasBountyClaimed(coord)) return;
		List<int> cols = [.. SavedBountyClaimedCols];
		List<int> rows = [.. SavedBountyClaimedRows];
		cols.Add(coord.col);
		rows.Add(coord.row);
		SavedBountyClaimedCols = cols.ToArray();
		SavedBountyClaimedRows = rows.ToArray();
	}

	private static void MarkCurrentActEnemies(Player owner, int actIndex, ActMap? map)
	{
		if (map == null)
		{
			return;
		}

		RunState runState = (RunState)owner.RunState;

		List<RzdiyHex069Rune> holders = runState.Players
			.Select(static player => player.GetRelic<RzdiyHex069Rune>())
			.OfType<RzdiyHex069Rune>()
			.ToList();
		if (holders.Count == 0)
		{
			return;
		}

		foreach (RzdiyHex069Rune holder in holders) holder.ResetClaimedForAct(actIndex);

		List<MapPoint> pool = map.GetAllMapPoints()
			.Where(static point => point.PointType is MapPointType.Monster or MapPointType.Elite)
			.OrderBy(static point => point.coord.row)
			.ThenBy(static point => point.coord.col)
			.ToList();
		if (pool.Count == 0)
		{
			return;
		}

		int count = Math.Min(MarkCount, pool.Count);
		List<MapPoint> chosen = [];
		for (int i = 0; i < count; i++)
		{
			int index = HextechStableRandom.IndexFromRawParts(
				pool.Count,
				runState.Rng.StringSeed,
				"rdiy-hex069-mark",
				actIndex.ToString(),
				i.ToString());
			MapPoint point = pool[index];
			pool.RemoveAt(index);
			chosen.Add(point);
		}

		// 清掉本图上的旧 RzdiyHex069Rune 标签（跨层抄来的/上一次刷新带来的），只重建本幕未领的 7 个标记。
		foreach (MapPoint point in map.GetAllMapPoints())
		{
			foreach (RzdiyHex069Rune stale in point.Quests.OfType<RzdiyHex069Rune>().ToList())
			{
				point.RemoveQuest(stale);
			}
		}

		foreach (RzdiyHex069Rune holder in holders)
		{
			foreach (MapPoint point in chosen)
			{
				if (holder.HasBountyClaimed(point.coord)) continue;
				if (!point.Quests.Contains(holder)) point.AddQuest(holder);
			}
		}
	}

	public override async Task AfterCombatVictory(CombatRoom room)
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		MapPoint? point = Owner.RunState.CurrentMapPoint;
		if (point == null || !point.Quests.Contains(this))
		{
			return;
		}

		// 只认实际 Monster/Elite 节点（防止标记被其它改图留在了别的房间）；旧/跨层标签直接摘掉，不给钱。
		if (point.PointType is not (MapPointType.Monster or MapPointType.Elite))
		{
			point.RemoveQuest(this);
			return;
		}

		point.RemoveQuest(this);
		ResetClaimedForAct(Owner.RunState.CurrentActIndex);
		MarkBountyClaimed(point.coord);
		Flash();
		await PlayerCmd.GainGold(VictoryGold, Owner);
	}
}
