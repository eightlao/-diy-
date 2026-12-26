using System.Collections;
using MegaCrit.Sts2.Core.Localization;

namespace HextechRunesrzdiy220;

/// <summary>
/// 每幕我方/敌方海克斯数量上限从 6 提到 36：只装拓展包即可生效，不改 HextechRunes 本体。
/// 本体把上限写死在 HextechRuneConfiguration.MaxActHexCount=6（ClampActHexCount 使用），
/// 敌方折叠面板的列数也钳在 6；这里用 Harmony 在运行期放宽，并同步说明文字与折叠布局。
/// </summary>
internal static class HextechCap36
{
	internal const int MaxHexCount = 36;
	// 折叠面板最多保留 10 列，超过按整行折行（避免 36 列把面板拉出屏幕）。
	internal const int MaxEnemyColumns = 10;
	private const string CountDescriptionKey = "HEXTECH_PLAYER_COUNT_DESCRIPTION";

	/// <summary>本体 ClampActHexCount 的替代：保留 0 下限，上限从 6 放宽到 36。</summary>
	internal static int ClampCount(int count) => Math.Clamp(count, 0, MaxHexCount);

	// 本体 HEXTECH_PLAYER_COUNT_DESCRIPTION 各语言都只在范围里出现一个 “6”（0～6 / 0 to 6 / …）。
	internal static string FixCountRangeText(string text) => text.Replace("6", "36", StringComparison.Ordinal);

	/// <summary>
	/// 把每幕的行拆成每段至多 columns 个的块：原版 RebuildRows 对每行只铺 columns 个格子、多出的图标会丢，
	/// 拆块后原版逻辑自然变成“每幕从新行开始、超列折行、末尾用空位补满”。
	/// </summary>
	internal static object? FlattenHexRows(IEnumerable rows, int columns)
	{
		List<object> sourceRows = [];
		Type? kind = null;
		foreach (object row in rows)
		{
			sourceRows.Add(row);
			kind ??= GetHexKindType(row.GetType());
		}

		if (kind == null)
		{
			return null;
		}

		Type rowInterface = typeof(IReadOnlyList<>).MakeGenericType(kind);
		Type listType = typeof(List<>).MakeGenericType(rowInterface);
		IList flat = (IList)Activator.CreateInstance(listType)!;
		foreach (object row in sourceRows)
		{
			List<object?> items = [];
			foreach (object? item in (IEnumerable)row)
			{
				items.Add(item);
			}

			if (items.Count == 0)
			{
				// 原版会给空行铺一整行空位；保留一行为空数组即可。
				flat.Add(Array.CreateInstance(kind, 0));
				continue;
			}

			for (int start = 0; start < items.Count; start += columns)
			{
				int length = Math.Min(columns, items.Count - start);
				Array chunk = Array.CreateInstance(kind, length);
				for (int i = 0; i < length; i++)
				{
					chunk.SetValue(items[start + i], i);
				}

				flat.Add(chunk);
			}
		}

		return flat;
	}

	private static Type? GetHexKindType(Type rowType)
	{
		if (rowType.IsArray)
		{
			return rowType.GetElementType();
		}

		foreach (Type implemented in rowType.GetInterfaces())
		{
			if (implemented.IsGenericType && implemented.GetGenericTypeDefinition() == typeof(IReadOnlyList<>))
			{
				return implemented.GetGenericArguments()[0];
			}
		}

		return null;
	}

	internal static int CountItems(object? collection)
	{
		if (collection is ICollection countable)
		{
			return countable.Count;
		}

		int count = 0;
		if (collection is IEnumerable enumerable)
		{
			foreach (object _ in enumerable)
			{
				count++;
			}
		}

		return count;
	}

	// ---- 上限：ClampActHexCount 的所有调用点（配置菜单 / 存档归一化 / 联机快照编解码）都经过它。 ----

	[HarmonyPatch]
	[PackPatch("shared.act-hex-count-36", "每幕海克斯数量上限 36")]
	private static class ClampActHexCountPatch
	{
		[HarmonyTargetMethod]
		private static MethodBase? Target() => HextechInternals.ClampActHexCount;

		[HarmonyPostfix]
		private static void Postfix(int count, ref int __result)
		{
			if (HextechInternals.ClampActHexCount == null)
			{
				return;
			}

			__result = HextechCap36.ClampCount(count);
		}
	}

	// 设置界面说明里的“0～6”同步成“0～36”（本体文本只读，这里只改运行期返回值，不写盘）。
	[HarmonyPatch(typeof(LocString), nameof(LocString.GetRawText))]
	[PackPatch("shared.act-hex-count-36-text", "每幕海克斯数量上限 36：说明文字")]
	private static class CountRangeTextPatch
	{
		[HarmonyPostfix]
		private static void Postfix(LocString __instance, ref string __result)
		{
			if (__instance.LocEntryKey == HextechCap36.CountDescriptionKey && !string.IsNullOrEmpty(__result))
			{
				__result = HextechCap36.FixCountRangeText(__result);
			}
		}
	}

	// ---- 敌方海克斯图标 UI：列数上限 10 + 超列折行 + 平铺过多自动折叠 ----

	[HarmonyPatch]
	[PackPatch("ui.enemy-hex-count-36.columns", "敌方海克斯数量上限 36：折叠面板列数")]
	private static class EnemyColumnCapPatch
	{
		[HarmonyTargetMethod]
		private static MethodBase? Target() => HextechInternals.EnemyComputeReservedColumns;

		[HarmonyPostfix]
		private static void Postfix(object[] __args, ref int __result)
		{
			try
			{
				int max = 1;
				if (__args.Length >= 2 && __args[0] is { } modifier
					&& modifier.GetType().GetProperty("EnemyHexCountsByAct")?.GetValue(modifier) is IEnumerable counts)
				{
					foreach (object count in counts)
					{
						max = Math.Max(max, Convert.ToInt32(count));
					}
				}

				if (__args.Length >= 2 && __args[1] is IEnumerable rows)
				{
					foreach (object row in rows)
					{
						max = Math.Max(max, HextechCap36.CountItems(row));
					}
				}

				__result = Math.Clamp(max, 1, HextechCap36.MaxEnemyColumns);
			}
			catch (Exception ex)
			{
				PackLog.Warn("Cap36", $"enemy column cap skipped: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}

	[HarmonyPatch]
	[PackPatch("ui.enemy-hex-count-36.wrap", "敌方海克斯数量上限 36：折叠面板折行")]
	private static class EnemyCollapseWrapPatch
	{
		[HarmonyTargetMethod]
		private static MethodBase? Target() => HextechInternals.EnemyCollapseShow;

		[HarmonyPrefix]
		private static void Prefix(object[] __args)
		{
			try
			{
				if (__args.Length < 2 || __args[0] is not IEnumerable rows || __args[1] is not int reserved)
				{
					return;
				}

				int columns = Math.Clamp(reserved, 1, HextechCap36.MaxEnemyColumns);
				if (HextechCap36.FlattenHexRows(rows, columns) is { } flattened)
				{
					__args[0] = flattened;
					__args[1] = columns;
				}
			}
			catch (Exception ex)
			{
				PackLog.Warn("Cap36", $"enemy collapse wrap skipped: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}

	// 平铺模式最多摆 10 个图标；超过时即使没开「折叠敌方海克斯」也临时走折叠视图（只改内存偏好，不写盘）。
	[HarmonyPatch]
	[PackPatch("ui.enemy-hex-count-36.auto-collapse", "敌方海克斯数量上限 36：平铺过多自动折叠")]
	private static class EnemyAutoCollapsePatch
	{
		[HarmonyTargetMethod]
		private static MethodBase? Target() => HextechInternals.EnemyRefreshInternal;

		[HarmonyPrefix]
		private static void Prefix(object __0, out bool __state)
		{
			__state = false;
			try
			{
				if (HextechInternals.GetCollapseEnemyHexesPreference() is not false)
				{
					return;
				}

				if (HextechInternals.GetActiveMonsterHexCount(__0) <= HextechCap36.MaxEnemyColumns)
				{
					return;
				}

				__state = HextechInternals.SetCollapseEnemyHexesPreference(true);
			}
			catch (Exception ex)
			{
				PackLog.Warn("Cap36", $"enemy auto-collapse skipped: {ex.GetType().Name}: {ex.Message}");
			}
		}

		[HarmonyPostfix]
		private static void Postfix(bool __state)
		{
			if (__state)
			{
				HextechInternals.SetCollapseEnemyHexesPreference(false);
			}
		}
	}
}
