using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;
using HextechRunesrzdiy220;

namespace HextechRunesrzdiy220.Tests;

internal static partial class Program
{
	/// <summary>round248 回归：黄金罗盘多人同步加固——本端收尾未完成时暂缓投票/首领 ready/换幕，
	/// 暂存并回放较晚 generation 或来源尚未更新的新图票；换房期间不再跳过收尾，地图刷新延后到帧末。</summary>
	private static IEnumerable<string> CheckRound248Rules()
	{
		List<string> errors = [];
		void Check(bool ok, string label)
		{
			if (!ok)
			{
				errors.Add("round248: " + label);
			}
		}

		EnsureTestModelDb();
		string root = FindPackageDirectory();
		string gateSource = File.ReadAllText(Path.Combine(root, "src", "Map", "GoldenCompassMultiplayerGate.cs"));
		string adapterSource = File.ReadAllText(Path.Combine(root, "src", "Map", "GoldenCompassMapAdapter.cs"));

		// 1) 四个多人同步补丁必须真实安装。
		(Type Patch, MethodBase? Target, string Kind)[] patches =
		[
			(typeof(GoldenCompassVoteRelayPatch), AccessTools.Method(typeof(MapSelectionSynchronizer), nameof(MapSelectionSynchronizer.PlayerVotedForMapCoord)), "prefix"),
			(typeof(GoldenCompassVoteWaitPatch), AccessTools.Method(typeof(MapSelectionSynchronizer), nameof(MapSelectionSynchronizer.OnLocalPlayerVotedFor)), "prefix"),
			(typeof(GoldenCompassReadyWaitPatch), AccessTools.Method(typeof(ActChangeSynchronizer), nameof(ActChangeSynchronizer.SetLocalPlayerReady)), "prefix"),
			(typeof(GoldenCompassActMoveWaitPatch), AccessTools.Method(typeof(ActChangeSynchronizer), "MoveToNextAct"), "prefix"),
		];
		foreach ((Type patchType, MethodBase? target, string kind) in patches)
		{
			PackPatchAttribute? meta = patchType.GetCustomAttribute<PackPatchAttribute>();
			Check(meta != null && meta.Id.StartsWith("shared.golden-compass.", StringComparison.Ordinal), $"{patchType.Name} PackPatch metadata missing");
			Patches? info = target == null ? null : Harmony.GetPatchInfo(target);
			bool installed = info != null && info.Prefixes.Any(p => p.PatchMethod.DeclaringType == patchType);
			Check(installed, $"{patchType.Name} prefix not installed on {target?.Name ?? "missing target"} ({kind})");
		}

		// 2) 关键机制源码标记：票缓冲/回放、投票等待、ready/换幕等待、换房期间刷新延后、不提前推进位置缓冲。
		foreach (string marker in new[]
		{
			"RegisterPending", "ReplayBufferedVotes", "BufferVote", "DeferLocalVote", "DeferReady", "DeferActMove",
			"TaskContinuationOptions.ExecuteSynchronously", "Task.WhenAny", "Callable.From", "OnPlayerReady(me, runState.CurrentActIndex)",
			"pendingDuringRemap", "TryConsumeGuardBypass", "RemoveBufferedVote", "AllowNextGuardBypass",
			"shared.golden-compass.vote-relay", "shared.golden-compass.vote-wait", "shared.golden-compass.ready-wait", "shared.golden-compass.act-wait"
		})
		{
			Check(gateSource.Contains(marker, StringComparison.Ordinal), $"multiplayer gate source missing marker: {marker}");
		}
		foreach (string marker in new[]
		{
			"manager.IsChangingRooms", "Callable.From(() => FinishMapRefresh(runState, plan)).CallDeferred()",
			"ReplayBufferedVotes(manager.MapSelectionSynchronizer, runState)", "VanillaMembers.NextRoomId.SetValue(runState, nextRoomId)",
			"RegisterPending(__state.RunState, __result)"
		})
		{
			Check(adapterSource.Contains(marker, StringComparison.Ordinal), $"adapter source missing multiplayer marker: {marker}");
		}
		Check(!adapterSource.Contains("manager.RunLocationTargetedBuffer?.OnLocationChanged", StringComparison.Ordinal), "adapter must not advance RunLocationTargetedMessageBuffer in remap");
		Check(!adapterSource.Contains("tracksRun && (manager.IsChangingRooms || manager.IsCleaningUp)", StringComparison.Ordinal), "adapter must not skip remap merely because rooms are changing");
		Check(!adapterSource.Contains("!ReferenceEquals(runState.CurrentRoom, state.Room)", StringComparison.Ordinal), "adapter must not skip remap solely because the room reference changed");

		// 3) 待完成收尾注册表：完成前可见，完成后自动移除；不会把已完成任务算作 pending。
		RunState run = CreateGoldenCompassRun(1, secondBoss: false);
		TaskCompletionSource first = new();
		GoldenCompassMpGate.RegisterPending(run, first.Task);
		Check(GoldenCompassMpGate.HasPending(run), "unfinished remap task must count as pending");
		Check(GoldenCompassMpGate.SnapshotPending(run).Contains(first.Task), "snapshot must contain the unfinished remap task");
		first.SetResult();
		Check(!GoldenCompassMpGate.HasPending(run), "completed remap task must be removed from pending");
		Check(GoldenCompassMpGate.SnapshotPending(run).Length == 0, "completed remap task must not remain in snapshot");

		TaskCompletionSource second = new();
		GoldenCompassMpGate.RegisterPending(run, second.Task);
		TaskCompletionSource third = new();
		GoldenCompassMpGate.RegisterPending(run, third.Task);
		Check(GoldenCompassMpGate.SnapshotPending(run).Length == 2, "two unfinished remap tasks should both be tracked");
		second.SetResult();
		third.SetResult();
		Check(!GoldenCompassMpGate.HasPending(run), "all completed remap tasks must be cleared");
		Task[] empty = GoldenCompassMpGate.SnapshotPending(run);
		Check(empty.Length == 0 && GoldenCompassMpGate.WaitForPendingAsync(run).GetAwaiter().GetResult(), "waiting on an empty pending set must complete immediately");

		foreach (string error in errors)
		{
			yield return error;
		}
	}
}