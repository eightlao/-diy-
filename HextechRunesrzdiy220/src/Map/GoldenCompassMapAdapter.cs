using Godot;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Runs;

namespace HextechRunesrzdiy220;

/// <summary>
/// 黄金罗盘（原版先古遗物）的黄金路径图。A10 双首领时在 <see cref="GoldenPathActMap"/> 的单列路径后补第二首领；
/// 其它模式仍直接使用原版图，保持点位、类型与原版逐项一致。
/// </summary>
internal sealed class GoldenCompassActMap : CopiedActMap
{
	internal GoldenCompassActMap(IRunState runState)
		: base(new GoldenPathActMap(runState))
	{
		if (runState.Act.HasSecondBoss)
		{
			AppendSecondBoss();
		}
	}
}

/// <summary>黄金罗盘获得前，玩家所在的节点类别。</summary>
internal enum GoldenCompassNodeKind
{
	BeforeStart,
	Start,
	Regular,
	Boss,
	SecondBoss
}

/// <summary>获得黄金罗盘前的位置快照：节点类别、旧地图行号与旧楼层（ActFloor）。</summary>
internal readonly record struct GoldenCompassSourcePosition(GoldenCompassNodeKind Kind, int Row, int Floor, MapPointType PointType = MapPointType.Unassigned);

/// <summary>重建后的访问路径与所在位置。</summary>
internal readonly record struct GoldenCompassMapPlan(
	GoldenCompassSourcePosition Source,
	GoldenCompassNodeKind TargetKind,
	int TargetRow,
	int TargetFloor,
	IReadOnlyList<MapCoord> Visited)
{
	internal MapCoord? CurrentCoord => Visited.Count == 0 ? null : Visited[^1];
}

/// <summary>获得黄金罗盘前的快照，经 Harmony <c>__state</c> 从原版前/后缀之间传递。</summary>
internal sealed record GoldenCompassObtainState(RunState RunState, GoldenCompassSourcePosition Source)
{
	internal int ActIndex { get; init; }

	/// <summary>记下领取时的幕；迟到重放若已换幕就不再改写新一幕的地图。</summary>
	internal static GoldenCompassObtainState Capture(RunState runState, GoldenCompassSourcePosition source)
	{
		return new(runState, source)
		{
			ActIndex = runState.CurrentActIndex
		};
	}
}

/// <summary>
/// 黄金罗盘的地图重建规则。原版 <c>AfterObtained</c> 会调用 <c>GenerateMap()</c>，新图只有第 3 列的一条路径，
/// 旧的访问坐标会被 <c>RemoveStaleVisitedMapCoords</c> 清掉，导致中途获得时当前节点/可走路径丢失。
/// 原版 <c>ModifyGeneratedMap</c> 本身不区分幕次，所以第一/二/三幕都会生成 <see cref="GoldenPathActMap"/>；
/// 这里在保留原版流程的前提下，把访问记录与楼层重新落回新图：
/// 普通节点严格保持原行高；起点仍在起点；首领和 A10 第二首领分别落到新图对应的首领节点，避免已击败首领后又被留在普通节点。
/// </summary>
internal static class GoldenCompassMapRules
{
	internal const string LogTag = "GoldenCompass";

	internal static bool IsGoldenPathMap(ActMap map)
	{
		return map is GoldenPathActMap or GoldenCompassActMap;
	}

	/// <summary>获得前的真实位置。不能把旧地图的 Boss 行误当成新图的普通行：幕与人数不同时地图高度并不相同。</summary>
	internal static GoldenCompassSourcePosition Capture(IRunState runState)
	{
		int floor = runState.ActFloor;
		if (runState.CurrentMapCoord is not { } coord)
		{
			return new(GoldenCompassNodeKind.BeforeStart, -1, floor);
		}

		// 当前节点类型也要保留：新黄金图同一行可能是另一种节点，但玩家此刻仍在旧房间（例如休息处）。
		// 原版顶栏房间图标与 072/073/074 火堆飞行都以 CurrentMapPoint.PointType 判断当前房间。
		ActMap map = runState.Map;
		MapPointType pointType = map.GetPoint(coord)?.PointType ?? MapPointType.Unassigned;
		if (map.SecondBossMapPoint is { } secondBoss && secondBoss.coord.Equals(coord))
		{
			return new(GoldenCompassNodeKind.SecondBoss, coord.row, floor, pointType);
		}

		if (map.BossMapPoint.coord.Equals(coord))
		{
			return new(GoldenCompassNodeKind.Boss, coord.row, floor, pointType);
		}

		if (map.StartingMapPoint.coord.Equals(coord))
		{
			return new(GoldenCompassNodeKind.Start, coord.row, floor, pointType);
		}

		return new(GoldenCompassNodeKind.Regular, coord.row, floor, pointType);
	}

	/// <summary>
	/// 生成目标图上的完整访问路径。普通节点保持旧行号（超过新图长度才夹到最后普通行）；
	/// 旧 Boss / SecondBoss 映射到新图 Boss / SecondBoss；无当前位置时保持起点前状态。
	/// </summary>
	internal static GoldenCompassMapPlan CreatePlan(GoldenCompassSourcePosition source, ActMap target)
	{
		int startRow = target.StartingMapPoint.coord.row;
		int startCol = target.StartingMapPoint.coord.col;
		int lastRegularRow = target.GetRowCount() - 1;
		List<MapCoord> visited = [];
		void AddStartAndRowsThrough(int lastRow)
		{
			visited.Add(target.StartingMapPoint.coord);
			for (int row = startRow + 1; row <= lastRow; row++)
			{
				if (target.GetPoint(startCol, row) is { } point)
				{
					visited.Add(point.coord);
				}
			}
		}

		switch (source.Kind)
		{
			case GoldenCompassNodeKind.BeforeStart:
				return new(source, GoldenCompassNodeKind.BeforeStart, -1, 0, visited);

			case GoldenCompassNodeKind.Start:
				visited.Add(target.StartingMapPoint.coord);
				return new(source, GoldenCompassNodeKind.Start, startRow, startRow + 1, visited);

			case GoldenCompassNodeKind.Regular:
			{
				int lastRow = Math.Max(startRow + 1, lastRegularRow);
				int targetRow = Math.Clamp(source.Row, startRow + 1, lastRow);
				AddStartAndRowsThrough(targetRow);
				int actualRow = visited.Count > 0 ? visited[^1].row : startRow;
				return new(source, GoldenCompassNodeKind.Regular, actualRow, actualRow + 1, visited);
			}

			case GoldenCompassNodeKind.Boss:
			{
				AddStartAndRowsThrough(lastRegularRow);
				MapCoord boss = target.BossMapPoint.coord;
				visited.Add(boss);
				return new(source, GoldenCompassNodeKind.Boss, boss.row, boss.row + 1, visited);
			}

			case GoldenCompassNodeKind.SecondBoss when target.SecondBossMapPoint is { } secondBoss:
			{
				AddStartAndRowsThrough(lastRegularRow);
				visited.Add(target.BossMapPoint.coord);
				visited.Add(secondBoss.coord);
				return new(source, GoldenCompassNodeKind.SecondBoss, secondBoss.coord.row, secondBoss.coord.row + 1, visited);
			}

			default:
			{
				// 旧图有第二首领但新图没有（正常情况下 A10 会由 DoubleBossPatch 补上）：落到新图首领。
				AddStartAndRowsThrough(lastRegularRow);
				MapCoord boss = target.BossMapPoint.coord;
				visited.Add(boss);
				return new(source, GoldenCompassNodeKind.Boss, boss.row, boss.row + 1, visited);
			}
		}
	}

	internal static bool PlanFitsMap(GoldenCompassMapPlan plan, ActMap map)
	{
		return plan.Visited.All(map.HasPoint);
	}

	/// <summary>把重建后的访问路径、所在楼层、当前节点类型写回；位置通知立即更新，地图界面刷新在换房期间延后到下一帧。</summary>
	internal static void Apply(RunState runState, GoldenCompassMapPlan plan)
	{
		bool alreadyApplied = IsPlanCurrent(runState, plan);
		if (!alreadyApplied)
		{
			// AddVisitedMapCoord 每次都会把 NextRoomId 归零；同一地图节点内可能有事件→战斗等子房间，
			// 直接重放整条路径会把当前节点已用掉的房间 ID 重置，导致后续子房间 ID 与父房间冲突。先记下再补回。
			int nextRoomId = runState.NextRoomId;

			// ClearVisitedMapCoordsDebug 会同时把 ActFloor 归零；随后逐项补回并设定正确楼层。
			runState.ClearVisitedMapCoordsDebug();
			foreach (MapCoord coord in plan.Visited)
			{
				runState.AddVisitedMapCoord(coord);
			}
			if (VanillaMembers.NextRoomId != null)
			{
				VanillaMembers.NextRoomId.SetValue(runState, nextRoomId);
			}
			else
			{
				while (runState.NextRoomId < nextRoomId)
				{
					runState.GetAndIncrementNextRoomId();
				}
			}
			runState.ActFloor = plan.TargetFloor;

			// 当前节点保留旧房间的类型（只影响这一个已访问节点，后续节点仍全部是黄金路径节点）：
			// 否则当前实际房间与地图节点类型不一致，会带错顶栏图标，并让休息处上的 072/073/074 判定失效。
			if (plan.Source.PointType != MapPointType.Unassigned
				&& plan.CurrentCoord is { } currentCoord
				&& runState.Map.GetPoint(currentCoord) is { } currentPoint)
			{
				currentPoint.PointType = plan.Source.PointType;
			}
		}

		// 位置已经改变，需要像原版 AfterMapLocationChanged 一样更新选点来源；否则新图票会按旧坐标被拒绝。
		// 注意：不在这里调用 RunLocationTargetedBuffer.OnLocationChanged。所有网络消息都用该缓冲自己的
		// CurrentLocation 作为目标，它应在真正进入房间时由原版统一更新；提前更新会造成单端提前前进/重入。
		RunManager manager = RunManager.Instance;
		manager.MapSelectionSynchronizer?.OnLocationChanged(runState.MapLocation);

		if (manager.IsChangingRooms)
		{
			// 正在进入房间时可能处于消息派发/换房流程中，地图界面重建与缓冲票回放延后到本帧末；
			// 状态已立即写入，EnterMapPointInternal 末尾还会再调用一次原版位置通知。
			Callable.From(() => FinishMapRefresh(runState, plan)).CallDeferred();
			return;
		}

		FinishMapRefresh(runState, plan);
	}

	/// <summary>当前地图访问记录、楼层、当前节点类型是否已经是这个计划的结果（用于幂等和并发多次重建时只让最后一次刷新界面）。</summary>
	private static bool IsPlanCurrent(RunState runState, GoldenCompassMapPlan plan)
	{
		return runState.ActFloor == plan.TargetFloor
			&& runState.VisitedMapCoords.SequenceEqual(plan.Visited)
			&& (plan.Source.PointType == MapPointType.Unassigned
				|| (plan.CurrentCoord is { } current && runState.Map.GetPoint(current)?.PointType == plan.Source.PointType));
	}

	private static void FinishMapRefresh(RunState runState, GoldenCompassMapPlan plan)
	{

		if (!IsPlanCurrent(runState, plan))
		{
			return;
		}
		RunManager manager = RunManager.Instance;
		if (!ReferenceEquals(manager.DebugOnlyGetState(), runState) || manager.IsCleaningUp)
		{
			return;
		}

		ActMap map = runState.Map;
		if (!IsGoldenPathMap(map) || !PlanFitsMap(plan, map))
		{
			return;
		}

		manager.InvokeMapChanged(clearDrawings: true);

		// 起点行与首领行在打开地图时不会由原版补放 marker（Open 中按 row 跳过），这里统一放好；
		// 普通行原版 Open 会再设一次，提前设置也能覆盖“地图当前可见”的情况。
		if (plan.CurrentCoord is { } current)
		{
			try
			{
				NMapScreen.Instance?.InitMarker(current);
			}
			catch (Exception ex)
			{
				PackLog.Warn(LogTag, $"marker restore skipped: {ex.GetType().Name}: {ex.Message}");
			}
		}

		// 远端重放时，主机可能在本端生成新图/更新来源前就收到了新图票；这里在来源更新后把暂存票送回。
		GoldenCompassMpGate.ReplayBufferedVotes(manager.MapSelectionSynchronizer, runState);
	}
	internal static async Task CompleteAfterObtainAsync(Task original, GoldenCompassObtainState state)
	{
		await original;
		RunState runState = state.RunState;

		// 联机时远端奖励重放是 fire-and-forget，可能在本端生成期间处于换房流程；此时不能跳过，
		// 否则会一端应用、一端不应用导致永久分叉。换房期间只在 Apply 中延后地图刷新，状态仍立即写回。
		// 只有 RunManager 已切到别的 run / 正在清理，或已换幕（旧幕计划不能套到新幕）时才放弃。
		RunManager manager = RunManager.Instance;
		bool tracksRun = manager.DebugOnlyGetState() != null;
		if ((tracksRun && !ReferenceEquals(manager.DebugOnlyGetState(), runState)) || manager.IsCleaningUp)
		{
			PackLog.Warn(LogTag, "skip golden compass remap because the run ended or another run is active.");
			return;
		}
		if (runState.CurrentActIndex != state.ActIndex)
		{
			PackLog.Warn(LogTag, $"skip golden compass remap because the act changed while AfterObtained was running (act {state.ActIndex}->{runState.CurrentActIndex}).");
			return;
		}

		ActMap map = runState.Map;
		if (!IsGoldenPathMap(map))
		{
			PackLog.Warn(LogTag, $"after GoldenCompass.AfterObtained the map is {map.GetType().Name}, not golden path; skip remap.");
			return;
		}

		GoldenCompassMapPlan plan = CreatePlan(state.Source, map);
		if (!PlanFitsMap(plan, map))
		{
			PackLog.Error(LogTag, $"golden compass remap does not fit {map.GetType().Name}: source={state.Source.Kind} row={state.Source.Row}; visited={plan.Visited.Count}.");
			return;
		}

		try
		{
			Apply(runState, plan);
		}
		catch (Exception ex)
		{
			// 不能因为地图刷新异常把奖励/事件领取流程卡死；访问记录与楼层已经写入，重新打开地图仍可继续。
			PackLog.Warn(LogTag, $"map refresh failed after golden compass: {ex.GetType().Name}: {ex.Message}");
			return;
		}

		PackLog.Info(LogTag, $"adapted act {runState.CurrentActIndex + 1}: {state.Source.Kind} row={state.Source.Row} floor={state.Source.Floor} type={state.Source.PointType} -> {plan.TargetKind} row={plan.TargetRow} floor={plan.TargetFloor}; visited={plan.Visited.Count}, secondBoss={map.SecondBossMapPoint != null}.");
	}
}

/// <summary>
/// 黄金罗盘的两个补丁：
/// 1) AfterObtained 用前/后缀包住原版 Task，只追加“按旧楼层重建访问记录”的收尾，原版 GoldenPathAct 赋值与 GenerateMap 不变；
/// 2) ModifyGeneratedMap 在 A10 双首领幕把单首领黄金路径图换成带第二首领的副本。
/// </summary>
internal static class GoldenCompassMapAdapter
{
	[HarmonyPatch(typeof(GoldenCompass), nameof(GoldenCompass.AfterObtained))]
	[PackPatch("shared.golden-compass.midact-map", "黄金罗盘：第一/二/三幕任意时点获得时重建黄金地图并按原楼层定位")]
	private static class AfterObtainedPatch
	{
		[HarmonyPrefix]
		[HarmonyPriority(Priority.Low)]
		private static void Prefix(GoldenCompass __instance, out GoldenCompassObtainState? __state)
		{
			__state = null;
			try
			{
				if (__instance.Owner?.RunState is RunState runState)
				{
					__state = GoldenCompassObtainState.Capture(runState, GoldenCompassMapRules.Capture(runState));
				}
			}
			catch (Exception ex)
			{
				PackLog.Warn(GoldenCompassMapRules.LogTag, $"pre-obtain snapshot skipped; falling back to vanilla behavior: {ex.GetType().Name}: {ex.Message}");
			}
		}

		[HarmonyPostfix]
		private static void Postfix(GoldenCompassObtainState? __state, ref Task __result)
		{
			if (__state is null || __result is null)
			{
				return;
			}

			try
			{
				__result = GoldenCompassMapRules.CompleteAfterObtainAsync(__result, __state);
				GoldenCompassMpGate.RegisterPending(__state.RunState, __result);
			}
			catch (Exception ex)
			{
				PackLog.Warn(GoldenCompassMapRules.LogTag, $"post-obtain wrap skipped; falling back to vanilla task: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}

	[HarmonyPatch(typeof(GoldenCompass), nameof(GoldenCompass.ModifyGeneratedMap))]
	[PackPatch("shared.golden-compass.double-boss", "黄金罗盘：A10 双首领的黄金路径图保留第二个首领")]
	private static class DoubleBossPatch
	{
		[HarmonyPostfix]
		private static void Postfix(IRunState runState, ref ActMap __result)
		{
			try
			{
				if (__result is GoldenPathActMap && runState.Act.HasSecondBoss)
				{
					__result = new GoldenCompassActMap(runState);
				}
			}
			catch (Exception ex)
			{
				PackLog.Warn(GoldenCompassMapRules.LogTag, $"double-boss golden map skipped; keeping vanilla map: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}
}