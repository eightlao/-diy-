using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Map;
using System.Globalization;

namespace HextechRunesrzdiy180;

/// <summary>「稀世珍宝」（通用，棱彩）：每幕地图多出一批宝箱；宝箱有 65% 概率是双宝箱，打开时多一件遗物。</summary>
/// <remarks>
/// 双宝箱由种子、幕次和坐标算出，各端一致。算出的坐标同时存在遗物上，因为地图节点的任务标记不随存档保存，
/// 读档后要靠它重新标出来。
/// </remarks>
public sealed class RareTreasureRune : PackHexRune
{
	private const int DoubleTreasureChancePercent = 65;

	// 初始值是 -1，而第一幕是 0：必须按“不等于初始值”判断是否写入，否则第一幕的记录读档后会丢失。
	[SavedProperty(SerializationCondition.SaveIfNotPropertyDefault)]
	public int SavedDoubleTreasureActIndex { get; set; } = -1;

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	private int[] SavedDoubleTreasureCols { get; set; } = [];

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	private int[] SavedDoubleTreasureRows { get; set; } = [];

	public override ActMap ModifyGeneratedMap(IRunState runState, ActMap map, int actIndex)
	{
		return MapAugmentation.Apply(runState, map);
	}

	/// <summary>给双宝箱挂任务标记，地图上会显示出来；同时清掉不属于本幕的旧标记。</summary>
	public override Task AfterMapGenerated(ActMap map, int actIndex)
	{
		RunState runState = (RunState)Owner.RunState;
		List<MapCoord> doubles = [];
		foreach (MapPoint point in map.GetAllMapPoints())
		{
			bool isDouble = point.PointType == MapPointType.Treasure && IsDoubleTreasure(runState, point.coord, actIndex);
			RareTreasureRune[] marks = point.Quests.OfType<RareTreasureRune>().ToArray();
			if (!isDouble)
			{
				// 只清自己的标记，藏宝图等其他任务不动。
				foreach (RareTreasureRune mark in marks)
				{
					point.RemoveQuest(mark);
				}

				continue;
			}

			doubles.Add(point.coord);
			if (marks.Length == 0)
			{
				point.AddQuest(this);
			}
		}

		MapCoord[] ordered = doubles.OrderBy(static coord => coord.row).ThenBy(static coord => coord.col).ToArray();
		SavedDoubleTreasureActIndex = actIndex;
		SavedDoubleTreasureCols = ordered.Select(static coord => coord.col).ToArray();
		SavedDoubleTreasureRows = ordered.Select(static coord => coord.row).ToArray();
		return Task.CompletedTask;
	}

	public override bool TryModifyRewards(Player player, List<Reward> rewards, AbstractRoom? room)
	{
		if (player != Owner
			|| room is not TreasureRoom
			|| !Hook.ShouldGenerateTreasure(player.RunState, player)
			|| !IsAtDoubleTreasure())
		{
			return false;
		}

		rewards.Add(new RelicReward(player));
		return true;
	}

	private bool IsAtDoubleTreasure()
	{
		RunState runState = (RunState)Owner.RunState;
		return runState.CurrentMapCoord is { } coord
			&& SavedDoubleTreasureActIndex == runState.CurrentActIndex
			&& SavedDoubleTreasureCols.Zip(SavedDoubleTreasureRows).Any(saved => saved.First == coord.col && saved.Second == coord.row)
			&& runState.Map.GetPoint(coord) is { PointType: MapPointType.Treasure } point
			&& point.Quests.Any(static quest => quest is RareTreasureRune);
	}

	private static bool IsDoubleTreasure(RunState runState, MapCoord coord, int actIndex)
	{
		return HextechStableRandom.IndexFromRawParts(
			100,
			runState.Rng.StringSeed,
			"rare-treasure-double",
			actIndex.ToString(CultureInfo.InvariantCulture),
			coord.col.ToString(CultureInfo.InvariantCulture),
			coord.row.ToString(CultureInfo.InvariantCulture)) < DoubleTreasureChancePercent;
	}
}
