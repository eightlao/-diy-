using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Unlocks;
using HextechRunesrzdiy220;

namespace HextechRunesrzdiy220.Tests;

internal static partial class Program
{
	/// <summary>round247 回归：原版黄金罗盘在任意幕、任意时点获得后重建黄金路径图，并把玩家按旧楼层映射到新图；
	/// A10 双首领保留第二个首领，第一/三幕与第二幕使用同一黄金路径图，多人节点数也按原版规则处理。</summary>
	private static IEnumerable<string> CheckRound247Rules()
	{
		List<string> errors = [];
		void Check(bool ok, string label)
		{
			if (!ok)
			{
				errors.Add("round247: " + label);
			}
		}
		void CheckPlan(string label, GoldenCompassSourcePosition source, ActMap target, GoldenCompassNodeKind kind, int row, int floor, int count)
		{
			GoldenCompassMapPlan plan = GoldenCompassMapRules.CreatePlan(source, target);
			Check(plan.TargetKind == kind && plan.TargetRow == row && plan.TargetFloor == floor && plan.Visited.Count == count,
				$"{label}: plan expected {kind} row={row} floor={floor} count={count}, got {plan.TargetKind} row={plan.TargetRow} floor={plan.TargetFloor} count={plan.Visited.Count}");
			if (count == 0)
			{
				Check(plan.CurrentCoord == null, $"{label}: before-start plan must have no current coord");
				return;
			}
			Check(plan.CurrentCoord is { } current && current.col == 3 && current.row == row, $"{label}: current coord should be (3,{row})");
			for (int i = 0; i < plan.Visited.Count; i++)
			{
				MapCoord coord = plan.Visited[i];
				if (coord.col != 3 || coord.row != i)
				{
					Check(false, $"{label}: visited[{i}] expected (3,{i}), got ({coord.col},{coord.row})");
					break;
				}
			}
		}

		EnsureTestModelDb();

		// 1) 补丁必须真实安装：前/后缀包住 AfterObtained（保留原版 GoldenPathAct 与 GenerateMap），
		//    ModifyGeneratedMap 后缀负责 A10 双首领替换。
		Type? afterPatch = typeof(GoldenCompassMapAdapter).GetNestedType("AfterObtainedPatch", BindingFlags.NonPublic);
		Type? bossPatch = typeof(GoldenCompassMapAdapter).GetNestedType("DoubleBossPatch", BindingFlags.NonPublic);
		Check(afterPatch != null, "AfterObtainedPatch type missing");
		Check(bossPatch != null, "DoubleBossPatch type missing");
		if (afterPatch != null && bossPatch != null)
		{
			Check(afterPatch.GetCustomAttribute<PackPatchAttribute>()?.Id == "shared.golden-compass.midact-map", "AfterObtained patch id");
			Check(bossPatch.GetCustomAttribute<PackPatchAttribute>()?.Id == "shared.golden-compass.double-boss", "double-boss patch id");
			Patches? afterInfo = Harmony.GetPatchInfo(AccessTools.Method(typeof(GoldenCompass), nameof(GoldenCompass.AfterObtained)));
			Patches? modifyInfo = Harmony.GetPatchInfo(AccessTools.Method(typeof(GoldenCompass), nameof(GoldenCompass.ModifyGeneratedMap)));
			Check(afterInfo != null && afterInfo.Prefixes.Any(p => p.PatchMethod.DeclaringType == afterPatch), "AfterObtained prefix not installed");
			Check(afterInfo != null && afterInfo.Postfixes.Any(p => p.PatchMethod.DeclaringType == afterPatch), "AfterObtained postfix not installed");
			Check(modifyInfo != null && modifyInfo.Postfixes.Any(p => p.PatchMethod.DeclaringType == bossPatch), "ModifyGeneratedMap double-boss postfix not installed");
			MethodInfo? prefix = afterPatch.GetMethod("Prefix", BindingFlags.Static | BindingFlags.NonPublic);
			MethodInfo? postfix = afterPatch.GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic);
			Check(prefix != null && prefix.ReturnType == typeof(void), "AfterObtained prefix must not replace vanilla method");
			Check(postfix != null && postfix.GetParameters().Any(static parameter => parameter.ParameterType == typeof(Task).MakeByRefType()), "AfterObtained postfix must wrap original Task");
		}

		string root = FindPackageDirectory();
		string adapterSource = File.ReadAllText(Path.Combine(root, "src", "Map", "GoldenCompassMapAdapter.cs"));
		foreach (string marker in new[]
		{
			"CompleteAfterObtainAsync(__result, __state)", "RegisterPending(__state.RunState, __result)",
			"ClearVisitedMapCoordsDebug()", "ActFloor = plan.TargetFloor",
			"int nextRoomId = runState.NextRoomId", "VanillaMembers.NextRoomId.SetValue(runState, nextRoomId)", "while (runState.NextRoomId < nextRoomId)",
			"runState.CurrentActIndex != state.ActIndex",
			"GoldenCompassObtainState.Capture(runState, GoldenCompassMapRules.Capture(runState))",
			"currentPoint.PointType = plan.Source.PointType",
			"manager.MapSelectionSynchronizer?.OnLocationChanged(runState.MapLocation)",
			"manager.IsChangingRooms", "Callable.From(() => FinishMapRefresh(runState, plan)).CallDeferred()",
			"ReplayBufferedVotes(manager.MapSelectionSynchronizer, runState)",
			"InvokeMapChanged(clearDrawings: true)", "InitMarker(current)", "case GoldenCompassNodeKind.Boss:",
			"case GoldenCompassNodeKind.SecondBoss when target.SecondBossMapPoint is { } secondBoss:",
			"GoldenPathActMap or GoldenCompassActMap", "new GoldenCompassActMap(runState)"
		})
		{
			Check(adapterSource.Contains(marker, StringComparison.Ordinal), $"adapter source missing marker: {marker}");
		}
		Check(!adapterSource.Contains("manager.RunLocationTargetedBuffer?.OnLocationChanged", StringComparison.Ordinal), "adapter must not advance RunLocationTargetedMessageBuffer ahead of actual room entry");
		int locationSyncIndex = adapterSource.IndexOf("manager.MapSelectionSynchronizer?.OnLocationChanged", StringComparison.Ordinal);
		int mapRefreshIndex = adapterSource.IndexOf("InvokeMapChanged(clearDrawings: true)", StringComparison.Ordinal);
		Check(locationSyncIndex >= 0 && mapRefreshIndex > locationSyncIndex, "location-change notifications must happen before map refresh (otherwise vote source stays stale)");
		string copiedSource = File.ReadAllText(Path.Combine(root, "src", "Map", "CopiedActMap.cs"));
		Check(copiedSource.Contains("AppendSecondBoss()", StringComparison.Ordinal) && copiedSource.Contains("_secondBoss", StringComparison.Ordinal), "CopiedActMap must support appending the second boss");

		// 2) 原版黄金路径图：第二幕配置为 7 列、16 个普通节点（1..16）、首领第 17 行；多人少一个节点、首领第 16 行。
		RunState singleRun = CreateGoldenCompassRun(1, secondBoss: false);
		ActMap golden = new GoldenPathActMap(singleRun);
		Check(golden.GetColumnCount() == 7 && golden.GetRowCount() == 17, $"single golden size expected 7x17, got {golden.GetColumnCount()}x{golden.GetRowCount()}");
		Check(golden.StartingMapPoint.coord.Equals(new MapCoord(3, 0)) && golden.StartingMapPoint.PointType == MapPointType.Ancient, "single golden start should be (3,0) Ancient");
		Check(golden.BossMapPoint.coord.Equals(new MapCoord(3, 17)) && golden.BossMapPoint.PointType == MapPointType.Boss, "single golden boss should be (3,17) Boss");
		Check(golden.SecondBossMapPoint == null, "single golden map must not have a second boss");
		MapPointType[] goldenTypes =
		[
			MapPointType.Monster, MapPointType.Unknown, MapPointType.Monster, MapPointType.RestSite,
			MapPointType.Monster, MapPointType.RestSite, MapPointType.Unknown, MapPointType.Treasure,
			MapPointType.Unknown, MapPointType.Treasure, MapPointType.Unknown, MapPointType.Shop,
			MapPointType.Elite, MapPointType.RestSite, MapPointType.Elite, MapPointType.RestSite
		];
		for (int row = 1; row <= 16; row++)
		{
			List<MapPoint> points = golden.GetPointsInRow(row).ToList();
			Check(points.Count == 1 && points[0].coord.Equals(new MapCoord(3, row)) && points[0].PointType == goldenTypes[row - 1], $"single golden row {row} should have one node at (3,{row}) of type {goldenTypes[row - 1]}");
		}
		for (int row = 1; row < 16; row++)
		{
			MapPoint point = golden.GetPoint(3, row)!;
			Check(point.Children.Count == 1 && point.Children.Single().coord.Equals(new MapCoord(3, row + 1)), $"single golden row {row} must lead only to row {row + 1}");
		}
		Check(golden.StartingMapPoint.Children.Count == 1 && golden.StartingMapPoint.Children.Single().coord.Equals(new MapCoord(3, 1)), "single golden start must lead to (3,1)");
		Check(golden.GetPoint(3, 16)!.Children.Count == 1 && golden.GetPoint(3, 16)!.Children.Single() == golden.BossMapPoint, "single golden last regular node must lead to boss");
		Check(golden.BossMapPoint.Children.Count == 0, "single golden boss must have no children");

		// 多人：原版 GoldenPathActMap 删掉第 3 个普通节点（16 -> 15），首领行 16。
		Player mp1 = Player.CreateForNewRun<Deprived>(UnlockState.all, 1uL);
		Player mp2 = Player.CreateForNewRun<Deprived>(UnlockState.all, 2uL);
		RunState mpRun = RunState.CreateForTest(players: [mp1, mp2]);
		mpRun.CurrentActIndex = 1;
		ActMap mpGolden = new GoldenPathActMap(mpRun);
		Check(mpGolden.GetRowCount() == 16 && mpGolden.BossMapPoint.coord.Equals(new MapCoord(3, 16)), "mp golden should have 15 nodes and boss row 16");
		Check(mpGolden.GetPointsInRow(15).Count() == 1 && !mpGolden.GetPointsInRow(16).Any(), "mp golden rows 1..15 regular, boss at 16");
		ActMap a10Mp = new GoldenCompassActMap(CreateGoldenCompassRun(1, secondBoss: true, players: 2));
		Check(a10Mp.GetRowCount() == 16 && a10Mp.BossMapPoint.coord.Equals(new MapCoord(3, 16)) && a10Mp.SecondBossMapPoint is { } mpSecond && mpSecond.coord.Equals(new MapCoord(3, 17)), "mp A10 golden should add second boss at (3,17)");

		// 3) 原版 ModifyGeneratedMap 不区分幕次；第一/二/三幕都必须得到同一黄金路径格式。A10 时换成带第二首领的副本。
		MockCraftedActMap normalLike = new(7, 5, new MapPoint(3, 0) { PointType = MapPointType.Ancient }, new MapPoint(3, 5) { PointType = MapPointType.Boss });
		foreach (int actIndex in new[] { 0, 1, 2 })
		{
			RunState actRun = CreateGoldenCompassRun(actIndex, secondBoss: false);
			GoldenCompass compass = (GoldenCompass)ModelDb.Relic<GoldenCompass>().ToMutable();
			actRun.Players[0].AddRelicInternal(compass, -1, silent: true);
			compass.GoldenPathAct = actIndex;
			ActMap modified = compass.ModifyGeneratedMap(actRun, normalLike, actIndex);
			Check(modified is GoldenPathActMap, $"act {actIndex + 1}: non-A10 ModifyGeneratedMap must return vanilla GoldenPathActMap");
			Check(modified.GetRowCount() == 17 && modified.BossMapPoint.coord.Equals(new MapCoord(3, 17)), $"act {actIndex + 1}: golden layout must be identical to act 2 (boss row 17)");
		}

		RunState a10Run = CreateGoldenCompassRun(1, secondBoss: true);
		GoldenCompass a10Compass = (GoldenCompass)ModelDb.Relic<GoldenCompass>().ToMutable();
		a10Run.Players[0].AddRelicInternal(a10Compass, -1, silent: true);
		a10Compass.GoldenPathAct = 1;
		ActMap a10Modified = a10Compass.ModifyGeneratedMap(a10Run, normalLike, 1);
		Check(a10Modified is GoldenCompassActMap, "A10 ModifyGeneratedMap must return GoldenCompassActMap");
		Check(a10Modified.SecondBossMapPoint is { } a10Second && a10Second.coord.Equals(new MapCoord(3, 18)) && a10Modified.BossMapPoint.coord.Equals(new MapCoord(3, 17)), "A10 golden bosses should be (3,17) and (3,18)");

		// 带第二首领的副本必须保持原版黄金图逐点、逐类型、逐连线一致，只在首领后追加第二首领。
		ActMap a10Layout = new GoldenCompassActMap(CreateGoldenCompassRun(1, secondBoss: true));
		Dictionary<MapCoord, MapPoint> vanillaPoints = golden.GetAllMapPoints().ToDictionary(static point => point.coord);
		Dictionary<MapCoord, MapPoint> copyPoints = a10Layout.GetAllMapPoints().ToDictionary(static point => point.coord);
		Check(vanillaPoints.Count == 16 && copyPoints.Count == 16 && vanillaPoints.Keys.ToHashSet().SetEquals(copyPoints.Keys), "A10 golden copy must keep the same 16 grid points as vanilla");
		foreach ((MapCoord coord, MapPoint vanillaPoint) in vanillaPoints)
		{
			if (!copyPoints.TryGetValue(coord, out MapPoint? copyPoint))
			{
				continue;
			}
			Check(vanillaPoint.PointType == copyPoint.PointType, $"A10 golden copy type mismatch at ({coord.col},{coord.row})");
			Check(vanillaPoint.Children.Select(static child => child.coord).ToHashSet().SetEquals(copyPoint.Children.Select(static child => child.coord)), $"A10 golden copy child link mismatch at ({coord.col},{coord.row})");
		}
		Check(a10Layout.StartingMapPoint.coord.Equals(golden.StartingMapPoint.coord) && a10Layout.StartingMapPoint.Children.Select(static child => child.coord).SequenceEqual(golden.StartingMapPoint.Children.Select(static child => child.coord)), "A10 golden copy start/link mismatch");
		Check(a10Layout.BossMapPoint.Children.Count == 1 && a10Layout.BossMapPoint.Children.Single() == a10Layout.SecondBossMapPoint, "A10 golden boss must lead to second boss");
		Check(a10Layout.GetPoint(3, 18) == a10Layout.SecondBossMapPoint && a10Layout.HasPoint(new MapCoord(3, 18)), "A10 golden second boss must be addressable at (3,18)");

		// 4) 旧位置捕获：起点/普通/首领/第二首领；旧首领行号与新图行号不同，不能按新图判断旧节点类型。
		RunState captureRun = CreateGoldenCompassRun(1, secondBoss: false);
		captureRun.Map = golden;
		GoldenCompassSourcePosition beforeStart = GoldenCompassMapRules.Capture(captureRun);
		Check(beforeStart.Kind == GoldenCompassNodeKind.BeforeStart && beforeStart.Row == -1 && beforeStart.Floor == 0, "capture before start");
		captureRun.AddVisitedMapCoord(new MapCoord(3, 0));
		captureRun.ActFloor = 1;
		GoldenCompassSourcePosition atStart = GoldenCompassMapRules.Capture(captureRun);
		Check(atStart.Kind == GoldenCompassNodeKind.Start && atStart.Row == 0 && atStart.Floor == 1, "capture start row");
		captureRun.ClearVisitedMapCoordsDebug();
		captureRun.AddVisitedMapCoord(new MapCoord(3, 0));
		captureRun.AddVisitedMapCoord(new MapCoord(3, 5));
		captureRun.ActFloor = 6;
		GoldenCompassSourcePosition atRegular = GoldenCompassMapRules.Capture(captureRun);
		Check(atRegular.Kind == GoldenCompassNodeKind.Regular && atRegular.Row == 5 && atRegular.Floor == 6, "capture regular row");

		MockCraftedActMap oldStandardLike = new(7, 15, new MapPoint(3, 0) { PointType = MapPointType.Ancient }, new MapPoint(3, 15) { PointType = MapPointType.Boss });
		RunState oldBossRun = CreateGoldenCompassRun(1, secondBoss: false);
		oldBossRun.Map = oldStandardLike;
		oldBossRun.AddVisitedMapCoord(new MapCoord(3, 15));
		oldBossRun.ActFloor = 16;
		GoldenCompassSourcePosition atBoss = GoldenCompassMapRules.Capture(oldBossRun);
		Check(atBoss.Kind == GoldenCompassNodeKind.Boss && atBoss.Row == 15 && atBoss.Floor == 16, "capture old act2 boss row 15 as Boss");

		RunState secondBossRun = CreateGoldenCompassRun(1, secondBoss: true);
		ActMap a10Target = new GoldenCompassActMap(secondBossRun);
		secondBossRun.Map = a10Target;
		secondBossRun.AddVisitedMapCoord(new MapCoord(3, 17));
		secondBossRun.AddVisitedMapCoord(new MapCoord(3, 18));
		secondBossRun.ActFloor = 19;
		GoldenCompassSourcePosition atSecondBoss = GoldenCompassMapRules.Capture(secondBossRun);
		Check(atSecondBoss.Kind == GoldenCompassNodeKind.SecondBoss && atSecondBoss.Row == 18 && atSecondBoss.Floor == 19, "capture second boss row 18");

		// 5) 映射规则：普通节点严格保持原行高；旧 Boss/SecondBoss 映射到新图对应首领；无第二首领目标时回退首领。
		CheckPlan("before start", new(GoldenCompassNodeKind.BeforeStart, -1, 0), golden, GoldenCompassNodeKind.BeforeStart, -1, 0, 0);
		CheckPlan("start", new(GoldenCompassNodeKind.Start, 0, 1), golden, GoldenCompassNodeKind.Start, 0, 1, 1);
		CheckPlan("act2 regular row 5", new(GoldenCompassNodeKind.Regular, 5, 6), golden, GoldenCompassNodeKind.Regular, 5, 6, 6);
		CheckPlan("act2 regular row 14", new(GoldenCompassNodeKind.Regular, 14, 15), golden, GoldenCompassNodeKind.Regular, 14, 15, 15);
		CheckPlan("act1 old last regular row 15", new(GoldenCompassNodeKind.Regular, 15, 16), golden, GoldenCompassNodeKind.Regular, 15, 16, 16);
		CheckPlan("regular row 16", new(GoldenCompassNodeKind.Regular, 16, 17), golden, GoldenCompassNodeKind.Regular, 16, 17, 17);
		CheckPlan("regular row 99 clamp", new(GoldenCompassNodeKind.Regular, 99, 100), golden, GoldenCompassNodeKind.Regular, 16, 17, 17);
		CheckPlan("act2 old boss row 15", new(GoldenCompassNodeKind.Boss, 15, 16), golden, GoldenCompassNodeKind.Boss, 17, 18, 18);
		CheckPlan("act1 old boss row 16", new(GoldenCompassNodeKind.Boss, 16, 17), golden, GoldenCompassNodeKind.Boss, 17, 18, 18);
		CheckPlan("act3 old boss row 14", new(GoldenCompassNodeKind.Boss, 14, 15), golden, GoldenCompassNodeKind.Boss, 17, 18, 18);
		CheckPlan("a10 first boss", new(GoldenCompassNodeKind.Boss, 15, 16), a10Layout, GoldenCompassNodeKind.Boss, 17, 18, 18);
		CheckPlan("a10 second boss", new(GoldenCompassNodeKind.SecondBoss, 16, 17), a10Layout, GoldenCompassNodeKind.SecondBoss, 18, 19, 19);
		CheckPlan("second boss without target second boss", new(GoldenCompassNodeKind.SecondBoss, 15, 16), golden, GoldenCompassNodeKind.Boss, 17, 18, 18);
		CheckPlan("mp regular row 10", new(GoldenCompassNodeKind.Regular, 10, 11), mpGolden, GoldenCompassNodeKind.Regular, 10, 11, 11);
		CheckPlan("mp old boss row 14", new(GoldenCompassNodeKind.Boss, 14, 15), mpGolden, GoldenCompassNodeKind.Boss, 16, 17, 17);
		CheckPlan("mp a10 second boss", new(GoldenCompassNodeKind.SecondBoss, 15, 16), a10Mp, GoldenCompassNodeKind.SecondBoss, 17, 18, 18);

		// 6) 真正写回 RunState：访问记录、当前节点、楼层、可走子节点、双首领推进条件。
		RunState applyRun = CreateGoldenCompassRun(1, secondBoss: false);
		applyRun.Map = golden;
		applyRun.AddVisitedMapCoord(new MapCoord(0, 5));
		applyRun.ActFloor = 6;
		for (int i = 0; i < 3; i++)
		{
			applyRun.GetAndIncrementNextRoomId();
		}
		int nextRoomBefore = applyRun.NextRoomId;
		GoldenCompassSourcePosition applySource = GoldenCompassMapRules.Capture(applyRun);
		GoldenCompassMapPlan applyPlan = GoldenCompassMapRules.CreatePlan(applySource, golden);
		GoldenCompassMapRules.Apply(applyRun, applyPlan);
		Check(applyRun.VisitedMapCoords.Select(static coord => $"{coord.col},{coord.row}").SequenceEqual(new[] { "3,0", "3,1", "3,2", "3,3", "3,4", "3,5" }), "apply regular: visited path must be (3,0)..(3,5)");
		Check(applyRun.CurrentMapCoord is { } applyCurrent && applyCurrent.Equals(new MapCoord(3, 5)) && applyRun.ActFloor == 6, "apply regular: current (3,5), floor 6");
		Check(nextRoomBefore == 3 && applyRun.NextRoomId == nextRoomBefore, "apply must restore NextRoomId (3) instead of resetting it to 0 for same-node child rooms");
		Check(applyRun.Map.GetPoint(3, 5)!.Children.Count == 1 && applyRun.Map.GetPoint(3, 5)!.Children.Single().coord.Equals(new MapCoord(3, 6)), "apply regular: next travelable node must be (3,6)");

		RunState bossApplyRun = CreateGoldenCompassRun(1, secondBoss: true);
		ActMap bossApplyMap = new GoldenCompassActMap(bossApplyRun);
		bossApplyRun.Map = bossApplyMap;
		bossApplyRun.ActFloor = 6;
		GoldenCompassMapPlan bossApplyPlan = GoldenCompassMapRules.CreatePlan(new(GoldenCompassNodeKind.Boss, 15, 16), bossApplyMap);
		GoldenCompassMapRules.Apply(bossApplyRun, bossApplyPlan);
		Check(bossApplyRun.VisitedMapCoords.Count == 18 && bossApplyRun.CurrentMapCoord is { } bossCurrent && bossCurrent.Equals(new MapCoord(3, 17)) && bossApplyRun.ActFloor == 18, "apply A10 first boss: current (3,17), floor 18, 18 visited");
		Check(bossApplyRun.CurrentMapPoint == bossApplyMap.BossMapPoint && bossApplyMap.SecondBossMapPoint != null, "apply A10 first boss: current is boss and second boss exists (rewards proceed must open map)");
		GoldenCompassMapPlan secondApplyPlan = GoldenCompassMapRules.CreatePlan(new(GoldenCompassNodeKind.SecondBoss, 16, 17), bossApplyMap);
		GoldenCompassMapRules.Apply(bossApplyRun, secondApplyPlan);
		Check(bossApplyRun.VisitedMapCoords.Count == 19 && bossApplyRun.CurrentMapCoord is { } secondCurrent && secondCurrent.Equals(new MapCoord(3, 18)) && bossApplyRun.ActFloor == 19, "apply A10 second boss: current (3,18), floor 19, 19 visited");
		Check(bossApplyRun.CurrentMapPoint == bossApplyMap.SecondBossMapPoint && bossApplyMap.SecondBossMapPoint != null, "apply A10 second boss: current is second boss (rewards proceed must change act)");

		// 7) 原版 AfterObtained 完成后的收尾（RelicCmd 真正 await 的路径）：旧坐标不留、当前楼层正确写回。
		RunState completeRun = CreateGoldenCompassRun(1, secondBoss: false);
		completeRun.Map = golden;
		completeRun.AddVisitedMapCoord(new MapCoord(1, 5));
		completeRun.ActFloor = 6;
		GoldenCompassSourcePosition completeSource = GoldenCompassMapRules.Capture(completeRun);
		GoldenCompassObtainState obtainState = GoldenCompassObtainState.Capture(completeRun, completeSource);
		Check(obtainState.ActIndex == completeRun.CurrentActIndex, "state must capture current act for late-remap guard");
		GoldenCompassMapRules.CompleteAfterObtainAsync(Task.CompletedTask, obtainState).GetAwaiter().GetResult();
		Check(completeRun.CurrentMapCoord is { } completeCurrent && completeCurrent.Equals(new MapCoord(3, 5)) && completeRun.ActFloor == 6 && completeRun.VisitedMapCoords.Count == 6, "CompleteAfterObtainAsync must remap old visited to golden row 5 after vanilla generation");

		// 8) 当前节点保留旧房间类型：只改当前已访问节点，后续节点仍为黄金路径节点；
		//    休息处/商店等当前房间不会被新图同行类型覆盖（顶栏与 072/073/074 依赖此类型）。
		MockCraftedActMap oldRestMap = new(7, 15, new MapPoint(3, 0) { PointType = MapPointType.Ancient }, new MapPoint(3, 15) { PointType = MapPointType.Boss });
		oldRestMap.Put(1, 7, MapPointType.RestSite);
		RunState restRun = CreateGoldenCompassRun(1, secondBoss: false);
		restRun.Map = oldRestMap;
		restRun.AddVisitedMapCoord(new MapCoord(0, 6));
		restRun.AddVisitedMapCoord(new MapCoord(1, 7));
		restRun.ActFloor = 8;
		GoldenCompassSourcePosition restSource = GoldenCompassMapRules.Capture(restRun);
		Check(restSource.Kind == GoldenCompassNodeKind.Regular && restSource.Row == 7 && restSource.PointType == MapPointType.RestSite, "capture old rest site current type");
		GoldenCompassObtainState restState = GoldenCompassObtainState.Capture(restRun, restSource);
		restRun.Map = golden;
		GoldenCompassMapRules.CompleteAfterObtainAsync(Task.CompletedTask, restState).GetAwaiter().GetResult();
		Check(restRun.CurrentMapCoord is { } restCurrent && restCurrent.Equals(new MapCoord(3, 7)) && restRun.ActFloor == 8 && restRun.CurrentMapPoint?.PointType == MapPointType.RestSite, "current node (3,7) must keep RestSite type for top bar and 072/073/074");
		Check(restRun.Map.GetPoint(3, 8)?.PointType == MapPointType.Treasure && restRun.Map.GetPoint(3, 9)?.PointType == MapPointType.Unknown, "future nodes after current must remain golden path types");
		foreach (string error in errors)
		{
			yield return error;
		}
	}

	private static RunState CreateGoldenCompassRun(int actIndex, bool secondBoss, int players = 1)
	{
		RunState run;
		if (players == 1)
		{
			run = RunState.CreateForTest();
		}
		else
		{
			Player local = Player.CreateForNewRun<Deprived>(UnlockState.all, 1uL);
			Player remote = Player.CreateForNewRun<Deprived>(UnlockState.all, 2uL);
			run = RunState.CreateForTest(players: [local, remote]);
		}

		run.CurrentActIndex = actIndex;
		if (secondBoss)
		{
			run.Acts[actIndex].SetSecondBossEncounter(ModelDb.Encounter<TheInsatiableBoss>());
		}

		return run;
	}
}