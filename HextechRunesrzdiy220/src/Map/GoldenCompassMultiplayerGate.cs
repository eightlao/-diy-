using System.Runtime.CompilerServices;
using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;

namespace HextechRunesrzdiy220;

/// <summary>
/// 黄金罗盘多人同步辅助：
/// 1) 记录本端尚未完成的黄金罗盘 AfterObtained 任务；本地投票、首领 ready、换幕都会等待它们；
/// 2) 主机/客户端在本地地图尚未追上更晚 mapGenerationCount 时，先暂存新图票，等本地 remap 完成并更新来源后回放。
/// 原版奖励重放/商店购买在非获得者端是 fire-and-forget，不能假设它先于投票完成；这里不改奖励协议，
/// 只利用“全票通过/全员 ready 才移动”的既有屏障，把本端完成状态补齐，避免单端提前前进或丢票死锁。
/// </summary>
internal static class GoldenCompassMpGate
{
	private const string LogTag = GoldenCompassMapRules.LogTag;
	private const int WaitTimeoutSeconds = 15;

	private static readonly object Gate = new();

	private static bool _bypassNextGuard;

	private sealed class PendingRemaps
	{
		internal readonly List<Task> Tasks = [];
	}

	private sealed class VoteBuffer
	{
		internal readonly Dictionary<ulong, (Player Player, MapVote Vote)> Votes = [];
	}

	private sealed class DeferredActionState
	{
		internal MapCoord? Coord;
		internal bool Running;
	}

	private static readonly ConditionalWeakTable<RunState, PendingRemaps> Pending = new();
	private static readonly ConditionalWeakTable<MapSelectionSynchronizer, VoteBuffer> Buffers = new();
	private static readonly ConditionalWeakTable<MapSelectionSynchronizer, DeferredActionState> DeferredVotes = new();
	private static readonly ConditionalWeakTable<ActChangeSynchronizer, DeferredActionState> DeferredReadies = new();
	private static readonly ConditionalWeakTable<ActChangeSynchronizer, DeferredActionState> DeferredMoves = new();

	internal static void RegisterPending(RunState runState, Task task)
	{
		if (task.IsCompleted)
		{
			return;
		}

		PendingRemaps state;
		lock (Gate)
		{
			state = Pending.GetOrCreateValue(runState);
			state.Tasks.Add(task);
		}

		_ = task.ContinueWith(
			completed =>
			{
				lock (Gate)
				{
					state.Tasks.Remove(completed);
				}
			},
			CancellationToken.None,
			TaskContinuationOptions.ExecuteSynchronously,
			TaskScheduler.Default);
	}

	internal static bool HasPending(RunState runState)
	{
		lock (Gate)
		{
			if (!Pending.TryGetValue(runState, out PendingRemaps? state))
			{
				return false;
			}

			state.Tasks.RemoveAll(static task => task.IsCompleted);
			return state.Tasks.Count > 0;
		}
	}

	internal static Task[] SnapshotPending(RunState runState)
	{
		lock (Gate)
		{
			if (!Pending.TryGetValue(runState, out PendingRemaps? state))
			{
				return [];
			}

			state.Tasks.RemoveAll(static task => task.IsCompleted);
			return state.Tasks.ToArray();
		}
	}

	/// <summary>等待本端所有黄金罗盘收尾任务；超时返回 false，调用方记日志后按原动作继续（或按各入口的超时策略处理），避免无限挂起。</summary>
	internal static async Task<bool> WaitForPendingAsync(RunState runState)
	{
		DateTime deadline = DateTime.UtcNow.AddSeconds(WaitTimeoutSeconds);
		while (true)
		{
			Task[] tasks = SnapshotPending(runState);
			if (tasks.Length == 0)
			{
				return true;
			}

			TimeSpan remaining = deadline - DateTime.UtcNow;
			if (remaining <= TimeSpan.Zero)
			{
				return false;
			}

			Task all = Task.WhenAll(tasks);
			using CancellationTokenSource delayCancellation = new();
			Task finished = await Task.WhenAny(all, Task.Delay(remaining, delayCancellation.Token));
			delayCancellation.Cancel();
			if (finished != all)
			{
				return false;
			}

			try
			{
				await all;
			}
			catch (Exception)
			{
				// 单个收尾失败由黄金罗盘自己的日志记录；这里只等待并继续。
			}
		}
	}

	/// <summary>等待超时后允许下一次本端选点/ready/换幕动作绕过等待，避免界面永久卡住；正常完成时不会使用。</summary>
	internal static void AllowNextGuardBypass()
	{
		lock (Gate)
		{
			_bypassNextGuard = true;
		}
	}

	internal static bool TryConsumeGuardBypass()
	{
		lock (Gate)
		{
			bool value = _bypassNextGuard;
			_bypassNextGuard = false;
			return value;
		}
	}

	internal static void ClearGuardBypass()
	{
		lock (Gate)
		{
			_bypassNextGuard = false;
		}
	}

	internal static void BufferVote(MapSelectionSynchronizer synchronizer, Player player, MapVote vote)
	{
		lock (Gate)
		{
			VoteBuffer buffer = Buffers.GetOrCreateValue(synchronizer);
			buffer.Votes[player.NetId] = (player, vote);
		}
	}

	internal static void RemoveBufferedVote(MapSelectionSynchronizer synchronizer, Player player)
	{
		lock (Gate)
		{
			if (Buffers.TryGetValue(synchronizer, out VoteBuffer? buffer))
			{
				buffer.Votes.Remove(player.NetId);
			}
		}
	}

	/// <summary>本端地图/来源更新后，把之前因 generation 或来源暂时不匹配而暂存的新图票回放给原版选点器。</summary>
	internal static void ReplayBufferedVotes(MapSelectionSynchronizer? synchronizer, RunState runState)
	{
		if (synchronizer == null || !ReferenceEquals(RunManager.Instance.DebugOnlyGetState(), runState))
		{
			return;
		}

		List<(Player Player, MapVote Vote)> snapshot;
		lock (Gate)
		{
			if (!Buffers.TryGetValue(synchronizer, out VoteBuffer? buffer) || buffer.Votes.Count == 0)
			{
				return;
			}

			snapshot = buffer.Votes.Values.ToList();
			buffer.Votes.Clear();
		}

		List<(ulong PlayerId, Player Player, MapVote Vote)> future = [];
		foreach ((Player player, MapVote vote) in snapshot)
		{
			if (!ReferenceEquals(RunManager.Instance.DebugOnlyGetState(), runState))
			{
				return;
			}

			if (vote.mapGenerationCount > synchronizer.MapGenerationCount)
			{
				future.Add((player.NetId, player, vote));
				continue;
			}

			if (vote.mapGenerationCount < synchronizer.MapGenerationCount)
			{
				continue;
			}

			if (!runState.Map.HasPoint(vote.coord))
			{
				PackLog.Warn(LogTag, $"dropped buffered map vote from {player.NetId}: coord ({vote.coord.col},{vote.coord.row}) not in current map.");
				continue;
			}

			try
			{
				// 回放发生在收尾任务内部（pending 仍为 true），需要绕过本次的 pending 暂存，直接进入原版校验。
				AllowNextGuardBypass();
				synchronizer.PlayerVotedForMapCoord(player, runState.MapLocation, vote);
			}
			catch (Exception ex)
			{
				PackLog.Warn(LogTag, $"replaying buffered map vote failed: player={player.NetId} error={ex.GetType().Name}: {ex.Message}");
			}
			finally
			{
				ClearGuardBypass();
			}
		}

		if (future.Count > 0)
		{
			lock (Gate)
			{
				VoteBuffer buffer = Buffers.GetOrCreateValue(synchronizer);
				foreach ((ulong playerId, Player player, MapVote vote) in future)
				{
					if (!buffer.Votes.ContainsKey(playerId))
					{
						buffer.Votes[playerId] = (player, vote);
					}
				}
			}
		}
	}

	internal static void DeferLocalVote(MapSelectionSynchronizer synchronizer, RunState runState, MapCoord coord)
	{
		DeferredActionState state;
		bool start = false;
		lock (Gate)
		{
			state = DeferredVotes.GetOrCreateValue(synchronizer);
			state.Coord = coord;
			if (!state.Running)
			{
				state.Running = true;
				start = true;
			}
		}

		if (start)
		{
			TaskHelper.RunSafely(WaitAndVoteAsync(synchronizer, runState, state));
		}
	}

	private static async Task WaitAndVoteAsync(MapSelectionSynchronizer synchronizer, RunState runState, DeferredActionState state)
	{
		try
		{
			bool drained = await WaitForPendingAsync(runState);
			if (!drained)
			{
				PackLog.Warn(LogTag, "timed out waiting for pending GoldenCompass remaps before local map vote; sending vote anyway.");
			}

			Callable.From(() =>
			{
				MapCoord? coord;
				lock (Gate)
				{
					coord = state.Coord;
					state.Coord = null;
					state.Running = false;
				}

				if (coord is not { } value || !ReferenceEquals(RunManager.Instance.DebugOnlyGetState(), runState))
				{
					return;
				}

				if (drained && HasPending(runState))
				{
					DeferLocalVote(synchronizer, runState, value);
					return;
				}

				try
				{
					if (!drained)
					{
						AllowNextGuardBypass();
					}

					synchronizer.OnLocalPlayerVotedFor(value);
				}
				finally
				{
					ClearGuardBypass();
				}
			}).CallDeferred();
		}
		catch (Exception ex)
		{
			lock (Gate)
			{
				state.Coord = null;
				state.Running = false;
			}

			PackLog.Warn(LogTag, $"deferred local vote failed: {ex.GetType().Name}: {ex.Message}");
		}
	}

	internal static void DeferReady(ActChangeSynchronizer synchronizer, RunState runState)
	{
		DeferredActionState state;
		bool start = false;
		lock (Gate)
		{
			state = DeferredReadies.GetOrCreateValue(synchronizer);
			if (!state.Running)
			{
				state.Running = true;
				start = true;
			}
		}

		if (start)
		{
			TaskHelper.RunSafely(WaitAndReadyAsync(synchronizer, runState, state));
		}
	}

	private static async Task WaitAndReadyAsync(ActChangeSynchronizer synchronizer, RunState runState, DeferredActionState state)
	{
		try
		{
			bool drained = await WaitForPendingAsync(runState);
			if (!drained)
			{
				PackLog.Warn(LogTag, "timed out waiting for pending GoldenCompass remaps before next-act ready; sending ready anyway.");
			}

			Callable.From(() =>
			{
				lock (Gate)
				{
					state.Running = false;
				}

				if (!ReferenceEquals(RunManager.Instance.DebugOnlyGetState(), runState))
				{
					return;
				}

				if (drained && HasPending(runState))
				{
					DeferReady(synchronizer, runState);
					return;
				}

				try
				{
					if (!drained)
					{
						AllowNextGuardBypass();
					}

					synchronizer.SetLocalPlayerReady();
				}
				finally
				{
					ClearGuardBypass();
				}
			}).CallDeferred();
		}
		catch (Exception ex)
		{
			lock (Gate)
			{
				state.Running = false;
			}

			PackLog.Warn(LogTag, $"deferred next-act ready failed: {ex.GetType().Name}: {ex.Message}");
		}
	}

	internal static void DeferActMove(ActChangeSynchronizer synchronizer, RunState runState)
	{
		DeferredActionState state;
		bool start = false;
		lock (Gate)
		{
			state = DeferredMoves.GetOrCreateValue(synchronizer);
			if (!state.Running)
			{
				state.Running = true;
				start = true;
			}
		}

		if (start)
		{
			TaskHelper.RunSafely(WaitAndActMoveAsync(synchronizer, runState, state));
		}
	}

	private static async Task WaitAndActMoveAsync(ActChangeSynchronizer synchronizer, RunState runState, DeferredActionState state)
	{
		try
		{
			bool drained = await WaitForPendingAsync(runState);
			if (!drained)
			{
				PackLog.Warn(LogTag, "timed out waiting for pending GoldenCompass remaps before next act; transitioning anyway.");
			}

			Callable.From(() =>
			{
				lock (Gate)
				{
					state.Running = false;
				}

				if (!ReferenceEquals(RunManager.Instance.DebugOnlyGetState(), runState))
				{
					return;
				}

				if (drained && HasPending(runState))
				{
					DeferActMove(synchronizer, runState);
					return;
				}

				try
				{
					if (!drained)
					{
						AllowNextGuardBypass();
					}

					Player? me = LocalContext.GetMe(runState);
					if (me != null)
					{
						synchronizer.OnPlayerReady(me, runState.CurrentActIndex);
					}
				}
				finally
				{
					ClearGuardBypass();
				}
			}).CallDeferred();
		}
		catch (Exception ex)
		{
			lock (Gate)
			{
				state.Running = false;
			}

			PackLog.Warn(LogTag, $"deferred next-act transition failed: {ex.GetType().Name}: {ex.Message}");
		}
	}
}

/// <summary>暂存更晚 mapGenerationCount 或黄金罗盘重定位过渡期的票；本地 remap 完成并更新来源后回放。</summary>
[HarmonyPatch(typeof(MapSelectionSynchronizer), nameof(MapSelectionSynchronizer.PlayerVotedForMapCoord))]
[PackPatch("shared.golden-compass.vote-relay", "黄金罗盘：跨端重定位期间暂存并回放新图票")]
internal static class GoldenCompassVoteRelayPatch
{
	[HarmonyPrefix]
	private static bool Prefix(MapSelectionSynchronizer __instance, Player player, MapLocation source, MapVote? destination)
	{
		if (GoldenCompassMpGate.TryConsumeGuardBypass())
		{
			return true;
		}

		if (player == null)
		{
			return true;
		}

		if (destination is not { } vote)
		{
			// 撤票必须先撤掉暂存票，否则延迟回放会把已撤回的票复活。
			GoldenCompassMpGate.RemoveBufferedVote(__instance, player);
			return true;
		}

		try
		{
			RunState? runState = RunManager.Instance.DebugOnlyGetState();
			if (runState == null)
			{
				return true;
			}

			bool futureGeneration = vote.mapGenerationCount > __instance.MapGenerationCount;
			// 收尾期间（生成/重定位尚未完成）到达的票一律先暂存；即使来源恰好相同也不在过渡态里处理，
			// 以免 RemoveStaleVisitedMapCoords 恰好保留同坐标、但 accepting source 仍是旧值时被原版拒绝。
			bool pendingDuringRemap = GoldenCompassMpGate.HasPending(runState)
				&& vote.mapGenerationCount >= __instance.MapGenerationCount;
			if (futureGeneration || pendingDuringRemap)
			{
				GoldenCompassMpGate.BufferVote(__instance, player, vote);
				return false;
			}

			if (vote.mapGenerationCount == __instance.MapGenerationCount && source.Equals(runState.MapLocation))
			{
				// 新票已直接到达，撤掉同玩家较早的暂存票，避免稍后被旧票覆盖。
				GoldenCompassMpGate.RemoveBufferedVote(__instance, player);
			}

			return true;
		}
		catch (Exception ex)
		{
			PackLog.Warn(GoldenCompassMapRules.LogTag, $"map vote relay prefix skipped: {ex.GetType().Name}: {ex.Message}");
			return true;
		}
	}
}

/// <summary>本端还有黄金罗盘收尾未完成时，本地点击的选点延后到收尾完成再投出。</summary>
[HarmonyPatch(typeof(MapSelectionSynchronizer), nameof(MapSelectionSynchronizer.OnLocalPlayerVotedFor))]
[PackPatch("shared.golden-compass.vote-wait", "黄金罗盘：本地地图收尾完成前暂缓投票")]
internal static class GoldenCompassVoteWaitPatch
{
	[HarmonyPrefix]
	private static bool Prefix(MapSelectionSynchronizer __instance, MapCoord coord)
	{
		if (GoldenCompassMpGate.TryConsumeGuardBypass())
		{
			return true;
		}

		try
		{
			RunState? runState = RunManager.Instance.DebugOnlyGetState();
			if (runState == null || !GoldenCompassMpGate.HasPending(runState))
			{
				return true;
			}

			GoldenCompassMpGate.DeferLocalVote(__instance, runState, coord);
			return false;
		}
		catch (Exception ex)
		{
			PackLog.Warn(GoldenCompassMapRules.LogTag, $"local vote wait prefix skipped: {ex.GetType().Name}: {ex.Message}");
			return true;
		}
	}
}

/// <summary>本端还有黄金罗盘收尾未完成时，首领奖励的 ready 延后发送。</summary>
[HarmonyPatch(typeof(ActChangeSynchronizer), nameof(ActChangeSynchronizer.SetLocalPlayerReady))]
[PackPatch("shared.golden-compass.ready-wait", "黄金罗盘：本地地图收尾完成前暂缓首领换幕 ready")]
internal static class GoldenCompassReadyWaitPatch
{
	[HarmonyPrefix]
	private static bool Prefix(ActChangeSynchronizer __instance)
	{
		if (GoldenCompassMpGate.TryConsumeGuardBypass())
		{
			return true;
		}

		try
		{
			RunState? runState = RunManager.Instance.DebugOnlyGetState();
			if (runState == null || !GoldenCompassMpGate.HasPending(runState))
			{
				return true;
			}

			GoldenCompassMpGate.DeferReady(__instance, runState);
			return false;
		}
		catch (Exception ex)
		{
			PackLog.Warn(GoldenCompassMapRules.LogTag, $"act ready wait prefix skipped: {ex.GetType().Name}: {ex.Message}");
			return true;
		}
	}
}

/// <summary>全员 ready 后若本端仍有迟到收尾，先完成收尾再真正进入下一幕。</summary>
[HarmonyPatch(typeof(ActChangeSynchronizer), "MoveToNextAct")]
[PackPatch("shared.golden-compass.act-wait", "黄金罗盘：本地地图收尾完成前暂缓进入下一幕")]
internal static class GoldenCompassActMoveWaitPatch
{
	[HarmonyPrefix]
	private static bool Prefix(ActChangeSynchronizer __instance)
	{
		if (GoldenCompassMpGate.TryConsumeGuardBypass())
		{
			return true;
		}

		try
		{
			RunState? runState = RunManager.Instance.DebugOnlyGetState();
			if (runState == null || !GoldenCompassMpGate.HasPending(runState))
			{
				return true;
			}

			GoldenCompassMpGate.DeferActMove(__instance, runState);
			return false;
		}
		catch (Exception ex)
		{
			PackLog.Warn(GoldenCompassMapRules.LogTag, $"act move wait prefix skipped: {ex.GetType().Name}: {ex.Message}");
			return true;
		}
	}
}
