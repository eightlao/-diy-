using System.Globalization;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;

namespace HextechRunes;

/// <summary>稀世珍宝（通用，棱彩）：随机把本层 8 个既有普通节点改成宝箱节点（不替换原宝箱）；宝箱节点 65% 概率成为双宝箱，其开启时获得一个遗物。</summary>
public sealed class RareTreasureRune : HextechRelicBase
{
	private const int DoubleTreasureChancePercent = 65;

	// 2026-12-22 round123：把「本幕标记为双宝箱的坐标」存到遗物上。
	// 原来只靠 (seed, CurrentActIndex, coord) 现算：跨幕后旧 Quest 标签若被复制/残留，
	// 仍可让同坐标的节点被当作双宝箱；改存 act+coords 并配合 AfterMapGenerated 清掉非本幕标签。
	// round156 同 025：int 默认值是 0，-1 是属性初始值。SaveIfNotTypeDefault 会漏掉 ActIndex=0；
	// 改用 SaveIfNotPropertyDefault，0 也进入序列化，避免两端保存字段状态不同步。
	[SavedProperty(SerializationCondition.SaveIfNotPropertyDefault)]
	public int SavedDoubleTreasureActIndex { get; set; } = -1;

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	private int[] SavedDoubleTreasureCols { get; set; } = Array.Empty<int>();

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	private int[] SavedDoubleTreasureRows { get; set; } = Array.Empty<int>();

	private bool HasSavedDoubleTreasureCoord(MapCoord coord)
	{
		int n = Math.Min(SavedDoubleTreasureCols.Length, SavedDoubleTreasureRows.Length);
		for (int i = 0; i < n; i++)
		{
			if (SavedDoubleTreasureCols[i] == coord.col && SavedDoubleTreasureRows[i] == coord.row) return true;
		}

		return false;
	}

	private void SetSavedDoubleTreasureCoords(int actIndex, HashSet<MapCoord> coords)
	{
		List<MapCoord> ordered = coords.OrderBy(static c => c.row).ThenBy(static c => c.col).ToList();
		SavedDoubleTreasureActIndex = actIndex;
		SavedDoubleTreasureCols = ordered.Select(static c => c.col).ToArray();
		SavedDoubleTreasureRows = ordered.Select(static c => c.row).ToArray();
	}

	public override ActMap ModifyGeneratedMap(IRunState runState, ActMap map, int actIndex)
	{
		return HextechMapAugmentation.Apply(runState, map, actIndex);
	}

	/// <summary>地图生成/读档后给 65% 双宝箱节点加任务星标，使其直接显示在地图上（原版 NNormalMapPoint 会在 Quests.Count &gt; 0 时显示标记）。</summary>
	public override Task AfterMapGenerated(ActMap map, int actIndex)
	{
		RunState runState = (RunState)Owner.RunState;

		// 只按「本次 map + 回调传入的 actIndex」重算本幕双宝箱坐标；不能误用 runState.CurrentActIndex
		// 或旧幕遗留的 Quest 标签（跨层标签 bug）。
		HashSet<MapCoord> valid = [];
		if (runState.Players.Any(static p => p.GetRelic<RareTreasureRune>() != null))
		{
			foreach (MapPoint point in map.GetAllMapPoints())
			{
				if (point.PointType != MapPointType.Treasure) continue;
				if (IsDoubleTreasure(runState, point.coord, actIndex)) valid.Add(point.coord);
			}
		}

		// 清掉跨层/过期/已不再宝箱的 RareTreasureRune 标签；只保留本幕 valid 坐标。
		// 注意：只 RemoveQuest(RareTreasureRune 实例)，不碰 SpoilsMap 的藏宝图标记与其它 Quest。
		foreach (MapPoint point in map.GetAllMapPoints())
		{
			bool keep = point.PointType == MapPointType.Treasure && valid.Contains(point.coord);
			if (!keep)
			{
				foreach (AbstractModel quest in point.Quests.Where(static q => q is RareTreasureRune).ToList())
				{
					point.RemoveQuest(quest);
				}
				continue;
			}

			if (!point.Quests.Any(static quest => quest is RareTreasureRune))
			{
				point.AddQuest(this);
			}
		}

		SetSavedDoubleTreasureCoords(actIndex, valid);
		return Task.CompletedTask;
	}

	public override bool TryModifyRewards(Player player, List<Reward> rewards, AbstractRoom? room)
	{
		if (player != Owner || room is not TreasureRoom)
		{
			return false;
		}

		if (!Hook.ShouldGenerateTreasure(player.RunState, player))
		{
			return false;
		}

		if (!IsDoubleTreasureChest(player))
		{
			return false;
		}

		rewards.Add(new RelicReward(player));
		return true;
	}

	internal static bool IsDoubleTreasureChest(Player player)
	{
		RunState runState = (RunState)player.RunState;
		if (runState.CurrentMapCoord is not { } coord) return false;

		// 2026-12-22 round123：只认「本幕保存过 + 坐标在当前保存的 double 集合 + 实际是 Treasure 节点
		// + 有 RareTreasureRune 星标」的宝箱，跨层锚定/任何节点都双宝箱的旧 bug 不再成立。
		RareTreasureRune? rune = player.GetRelic<RareTreasureRune>();
		if (rune == null
			|| rune.SavedDoubleTreasureActIndex != runState.CurrentActIndex
			|| !rune.HasSavedDoubleTreasureCoord(coord))
		{
			return false;
		}

		MapPoint? point = runState.Map?.GetPoint(coord);
		if (point == null || point.PointType != MapPointType.Treasure) return false;
		if (!point.Quests.Any(static q => q is RareTreasureRune)) return false;

		return IsDoubleTreasure(runState, coord, runState.CurrentActIndex);
	}

	internal static bool IsDoubleTreasure(RunState runState, MapCoord coord)
	{
		return IsDoubleTreasure(runState, coord, runState.CurrentActIndex);
	}

	internal static bool IsDoubleTreasure(RunState runState, MapCoord coord, int actIndex)
	{
		int roll = HextechStableRandom.IndexFromRawParts(
			100,
			runState.Rng.StringSeed,
			"rare-treasure-double",
			actIndex.ToString(CultureInfo.InvariantCulture),
			coord.col.ToString(CultureInfo.InvariantCulture),
			coord.row.ToString(CultureInfo.InvariantCulture));
		return roll < DoubleTreasureChancePercent;
	}
}
