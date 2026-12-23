using MegaCrit.Sts2.Core.Entities.Relics;

namespace HextechRunesrzdiy180;

// 其他模组的计数遗物没有对照表，也不知道数满时该补发什么，只能按遗物类自己声明的整数成员推断：
// 能停在数满前一格就停住，留给遗物自己触发；推断不出来就照加。
public sealed partial class RzdiyHex094Rune
{
	private const BindingFlags DeclaredMembers = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

	private static bool AdvanceModdedCounter(RelicModel relic)
	{
		RelicSnapshot snapshot = new(relic);
		try
		{
			int before = relic.DisplayAmount;
			if (!AddToCounters(relic, CounterBonus))
			{
				return false;
			}

			int after = relic.DisplayAmount;
			if (before >= 0 && after < 0)
			{
				// 显示的是剩余次数，加 2 已经超过上限。
				snapshot.Restore();
				return false;
			}

			if (FindCrossedThreshold(relic, before, after) is not { } threshold)
			{
				return true;
			}

			snapshot.Restore();
			int ready = threshold - 1;
			if (ready > before && ready < before + CounterBonus
				&& AddToCounters(relic, ready - before)
				&& relic.DisplayAmount == ready)
			{
				return true;
			}

			snapshot.Restore();
			return false;
		}
		catch (Exception ex)
		{
			// 读写的都是第三方代码，任何异常都可能出现。改到一半的计数会进存档，必须还原，也不能打断其他遗物。
			snapshot.Restore();
			PackLog.Warn("Rzdiy094", $"Counter change reverted for {relic.GetType().FullName}: {ex.GetBaseException().Message}");
			return false;
		}
	}

	/// <summary>遗物在 DynamicVars 里写明、且正好被这次增加越过的数字。候选不唯一时不猜。</summary>
	private static int? FindCrossedThreshold(RelicModel relic, int before, int after)
	{
		if (before < 0)
		{
			return null;
		}

		int[] candidates = relic.DynamicVars.Values
			.Select(static variable => variable.IntValue)
			.Where(value => value > 1 && value > before && value <= after)
			.Distinct()
			.ToArray();
		return candidates.Length == 1 ? candidates[0] : null;
	}

	/// <summary>给遗物自己声明的整数计数加上 <paramref name="delta"/>：先走属性，再补没有属性包装的字段。</summary>
	private static bool AddToCounters(RelicModel relic, int delta)
	{
		Type type = relic.GetType();
		FieldInfo[] fields = type.GetFields(DeclaredMembers)
			.Where(static field => field.FieldType == typeof(int) && !field.IsInitOnly)
			.ToArray();
		HashSet<FieldInfo> handled = [];
		bool changed = false;
		foreach (PropertyInfo property in type.GetProperties(DeclaredMembers).Where(static property => property.PropertyType == typeof(int)
			&& property.GetIndexParameters().Length == 0
			&& property is { CanRead: true, CanWrite: true }))
		{
			changed |= AddToProperty(relic, property, delta, fields, handled);
		}

		foreach (FieldInfo field in fields.Where(field => !handled.Contains(field) && !IsHistoryField(field)))
		{
			int value = (int)field.GetValue(relic)!;
			if (value <= int.MaxValue - delta)
			{
				field.SetValue(relic, value + delta);
				changed = true;
			}
		}

		if (changed)
		{
			VanillaMembers.RefreshRelicCounter?.Invoke(relic, null);
		}

		return changed;
	}

	private static bool AddToProperty(RelicModel relic, PropertyInfo property, int delta, FieldInfo[] fields, HashSet<FieldInfo> handled)
	{
		int[] before = fields.Select(field => (int)field.GetValue(relic)!).ToArray();
		try
		{
			int value = (int)property.GetValue(relic)!;
			if (value > int.MaxValue - delta)
			{
				return false;
			}

			property.SetValue(relic, value + delta);
		}
		catch (TargetInvocationException)
		{
			// 属性自己拒绝了这个值，例如超过上限；它的字段也不能再绕过属性去改。
			WriteFields(relic, fields, before);
			handled.UnionWith(fields.Where(field => IsBackingField(field, property)));
			return false;
		}

		FieldInfo[] touched = fields.Where((field, index) => (int)field.GetValue(relic)! != before[index]).ToArray();
		if (touched.Any(handled.Contains))
		{
			// 存档用的属性常与显示用的属性共用一个字段，同一个计数只能加一次。
			WriteFields(relic, fields, before);
			return false;
		}

		// 已到上限的属性不会改动字段，按名字认出它的字段，免得随后绕过属性直接去改。
		handled.UnionWith(touched);
		handled.UnionWith(fields.Where(field => IsBackingField(field, property)));
		return true;
	}

	private static void WriteFields(RelicModel relic, FieldInfo[] fields, int[] values)
	{
		for (int i = 0; i < fields.Length; i++)
		{
			fields[i].SetValue(relic, values[i]);
		}
	}

	private static bool IsBackingField(FieldInfo field, PropertyInfo property)
	{
		string name = field.Name.TrimStart('_');
		return name.Length > 0 && property.Name.EndsWith(name, StringComparison.OrdinalIgnoreCase);
	}

	/// <summary>记录上一回合或回合号的字段，以及只读自动属性的字段，都不是计数。</summary>
	private static bool IsHistoryField(FieldInfo field)
	{
		return field.Name.Contains("k__BackingField", StringComparison.Ordinal)
			|| field.Name.Contains("last", StringComparison.OrdinalIgnoreCase)
			|| field.Name.Contains("previous", StringComparison.OrdinalIgnoreCase)
			|| field.Name.Contains("round", StringComparison.OrdinalIgnoreCase);
	}

	/// <summary>改动前的整数字段与图标状态。</summary>
	private sealed class RelicSnapshot(RelicModel relic)
	{
		private readonly RelicStatus _status = relic.Status;
		private readonly (FieldInfo Field, object? Value)[] _fields = relic.GetType()
			.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
			.Where(static field => field.FieldType == typeof(int) && !field.IsInitOnly)
			.Select(field => (field, field.GetValue(relic)))
			.ToArray();

		internal void Restore()
		{
			foreach ((FieldInfo field, object? value) in _fields)
			{
				field.SetValue(relic, value);
			}

			relic.Status = _status;
			VanillaMembers.RefreshRelicCounter?.Invoke(relic, null);
		}
	}
}
