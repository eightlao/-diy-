using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Runs.History;

namespace HextechRunesrzdiy220;

/// <summary>
/// 火堆飞行的地图历史同步：原版把 MapPointHistory 当“每行一条”按 coord.row 取用。
/// 072 同排、074 回溯、以及回溯后再前进都会让行号与“到达次数”不再单调，因此：
/// 每次 AppendToMapPointHistory 后，把最新一条放回它所在的行槽（行槽仍是最新到访，列表末尾仍是当前房间）；
/// CurrentMapPointHistoryEntry 按光标行取当前条，避免回溯后把本房间统计写进别的行；
/// 读档时修复旧版 074 已产生的 append-only 历史，并初始化光标。
/// </summary>
internal static class FireFlightHistory
{
	private sealed class Cursor
	{
		internal int ActIndex;
		internal int Row;
	}

	private static readonly ConditionalWeakTable<RunState, Cursor> Cursors = new();

	internal static bool AnyHolder(IRunState runState) => FireFlightTravel.AnyHolder(runState);

	/// <summary>把刚追加到末尾的最新记录放回 row 行槽；正常前进（末位就是 row）不动，返回是否重排。</summary>
	internal static bool ReindexAfterAppend(List<MapPointHistoryEntry> history, int row)
	{
		if (history.Count == 0 || row < 0 || row >= history.Count - 1)
		{
			return false;
		}

		MapPointHistoryEntry newest = history[^1];
		history.RemoveAt(history.Count - 1);
		history[row] = newest;
		return true;
	}

	internal static MapPointHistoryEntry? ResolveCurrentEntry(IReadOnlyList<MapPointHistoryEntry> history, int? row)
	{
		return row is { } value && value >= 0 && value < history.Count ? history[value] : null;
	}

	/// <summary>
	/// 修复旧版 074（还没有本补丁时）留下的 append-only 历史：当时行槽可能错位、列表长度=访问次数>行数+1。
	/// 只有 history.Count==visited.Count 才能一一对应；旧 072 会删过历史条，此时已按行对齐，不重排。
	/// </summary>
	internal static List<MapPointHistoryEntry>? NormalizeLegacyAppendOnly(IReadOnlyList<MapPointHistoryEntry> history, IReadOnlyList<MapCoord> visited)
	{
		if (visited.Count == 0 || history.Count != visited.Count)
		{
			return null;
		}

		int maxRow = visited.Max(static coord => coord.row);
		if (maxRow < 0 || history.Count <= maxRow + 1)
		{
			return null;
		}

		MapPointHistoryEntry?[] slots = new MapPointHistoryEntry?[maxRow + 1];
		for (int i = 0; i < visited.Count; i++)
		{
			int row = visited[i].row;
			if (row < 0 || row > maxRow)
			{
				return null;
			}

			slots[row] = history[i];
		}

		if (slots.Any(static entry => entry == null))
		{
			return null;
		}

		return [.. slots.Select(static entry => entry!)];
	}

	private static void SetCursor(RunState runState, int actIndex, int row)
	{
		Cursor cursor = Cursors.GetOrCreateValue(runState);
		cursor.ActIndex = actIndex;
		cursor.Row = row;
	}

	private static bool TryGetCursor(RunState runState, out int actIndex, out int row)
	{
		if (Cursors.TryGetValue(runState, out Cursor? cursor))
		{
			actIndex = cursor.ActIndex;
			row = cursor.Row;
			return true;
		}

		actIndex = -1;
		row = -1;
		return false;
	}

	[HarmonyPatch(typeof(RunState), nameof(RunState.AppendToMapPointHistory))]
	[PackPatch("map.fire-flight.history-append", "火堆飞行：额外移动后的地图历史按行同步", Hexes = [typeof(RzdiyHex072Rune), typeof(RzdiyHex073Rune), typeof(RzdiyHex074Rune)])]
	private static class AppendHistoryPatch
	{
		[HarmonyPostfix]
		private static void Postfix(RunState __instance)
		{
			if (!AnyHolder(__instance) || __instance.CurrentMapCoord is not { } current)
			{
				return;
			}

			if (__instance.CurrentActIndex < 0 || __instance.CurrentActIndex >= __instance.MapPointHistory.Count)
			{
				return;
			}

			if (__instance.MapPointHistory[__instance.CurrentActIndex] is not List<MapPointHistoryEntry> history || history.Count == 0)
			{
				return;
			}

			ReindexAfterAppend(history, current.row);
			SetCursor(__instance, __instance.CurrentActIndex, current.row);
		}
	}

	[HarmonyPatch(typeof(RunState), "get_CurrentMapPointHistoryEntry")]
	[PackPatch("map.fire-flight.history-current", "火堆飞行：当前房间历史按光标行读取", Hexes = [typeof(RzdiyHex072Rune), typeof(RzdiyHex073Rune), typeof(RzdiyHex074Rune)])]
	private static class CurrentHistoryPatch
	{
		[HarmonyPostfix]
		private static void Postfix(RunState __instance, ref MapPointHistoryEntry? __result)
		{
			if (!TryGetCursor(__instance, out int actIndex, out int row)
				|| actIndex != __instance.CurrentActIndex
				|| __instance.CurrentActIndex < 0 || __instance.CurrentActIndex >= __instance.MapPointHistory.Count)
			{
				return;
			}

			MapPointHistoryEntry? current = ResolveCurrentEntry(__instance.MapPointHistory[__instance.CurrentActIndex], row);
			if (current != null)
			{
				__result = current;
			}
		}
	}

	/// <summary>读档后：旧 074 错位历史可修则修；无论是否修，都把光标设到当前行，后续移动保持行槽同步。</summary>
	[HarmonyPatch(typeof(RunState), nameof(RunState.FromSerializable))]
	[PackPatch("map.fire-flight.history-load", "火堆飞行：读档初始化并修复地图历史", Hexes = [typeof(RzdiyHex072Rune), typeof(RzdiyHex073Rune), typeof(RzdiyHex074Rune)])]
	private static class LoadHistoryPatch
	{
		[HarmonyPostfix]
		private static void Postfix(RunState __result)
		{
			if (__result == null || !AnyHolder(__result) || __result.CurrentMapCoord is not { } current)
			{
				return;
			}

			if (__result.CurrentActIndex < 0 || __result.CurrentActIndex >= __result.MapPointHistory.Count)
			{
				return;
			}

			if (__result.MapPointHistory[__result.CurrentActIndex] is List<MapPointHistoryEntry> history)
			{
				List<MapPointHistoryEntry>? normalized = NormalizeLegacyAppendOnly(history, __result.VisitedMapCoords);
				if (normalized != null)
				{
					history.Clear();
					history.AddRange(normalized);
				}
			}

			SetCursor(__result, __result.CurrentActIndex, current.row);
		}
	}
}
