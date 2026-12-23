using System.Runtime.CompilerServices;

namespace HextechRunesrzdiy180;

/// <summary>
/// 补丁的统一应用入口，约定与本体 <c>HextechPatcher</c> 一致：逐类应用、逐条汇报、失败按海克斯归因，
/// 并列出与其他模组共享的补丁点。需要先后关系的补丁必须显式声明优先级或 before/after，不依赖类型枚举顺序。
/// </summary>
internal static class PackPatcher
{
	/// <summary>本体的 Harmony ID，供 <c>[HarmonyBefore]</c>/<c>[HarmonyAfter]</c> 声明与本体补丁的先后。</summary>
	internal const string HextechRunesHarmonyId = "Natsuki.HextechRunes";

	private const string LogTag = "Patch";

	private enum PatchOutcome
	{
		Applied,
		Skipped,
		Failed
	}

	private static readonly List<(string Id, PatchOutcome Outcome)> Results = [];

	/// <summary>应用 <paramref name="assembly"/> 的全部补丁类，返回未能应用的必需补丁数量。</summary>
	internal static int ApplyAll(Harmony harmony, Assembly assembly)
	{
		int failures = 0;
		foreach (Type type in AccessTools.GetTypesFromAssembly(assembly))
		{
			PackPatchAttribute? meta = type.GetCustomAttribute<PackPatchAttribute>();
			bool declaresTarget = HarmonyMethodExtensions.GetFromType(type).Any();
			if (meta == null)
			{
				if (declaresTarget)
				{
					// 没有元数据就无法把失败归因到海克斯，也进不了补丁清单，因此不应用并计为失败。
					failures++;
					PackLog.Error(LogTag, $"[HarmonyPatch] class without [PackPatch] metadata was not applied: {type.FullName}");
				}

				continue;
			}

			try
			{
				PatchOutcome outcome = Apply(harmony, type, meta, declaresTarget);
				Results.Add((meta.Id, outcome));
			}
			catch (Exception ex)
			{
				Results.Add((meta.Id, meta.Optional ? PatchOutcome.Skipped : PatchOutcome.Failed));
				failures += meta.Optional ? 0 : 1;
				ReportFailure(meta, Unwrap(ex));
			}
		}

		return failures;
	}

	/// <summary>启动摘要：计数、跳过清单、缺失的私有成员，以及与其他模组共享的补丁点。</summary>
	internal static void LogSummary(Harmony harmony)
	{
		int applied = Results.Count(static result => result.Outcome == PatchOutcome.Applied);
		string[] skipped = Results
			.Where(static result => result.Outcome == PatchOutcome.Skipped)
			.Select(static result => result.Id)
			.ToArray();
		PackLog.Info(LogTag, $"Applied {applied}/{Results.Count} patch classes, skipped {skipped.Length}, failed {Results.Count - applied - skipped.Length}.");
		if (skipped.Length > 0)
		{
			PackLog.Info(LogTag, $"Skipped optional patches: {string.Join(", ", skipped)}");
		}

		// 静态字段到第一次使用才取值，先全部取一遍，缺失的成员才会都列在这里。
		RuntimeHelpers.RunClassConstructor(typeof(VanillaMembers).TypeHandle);
		RuntimeHelpers.RunClassConstructor(typeof(HextechInternals).TypeHandle);
		IReadOnlyList<string> missing = PackReflection.MissingMembers;
		if (missing.Count > 0)
		{
			PackLog.Warn(LogTag, $"{missing.Count} private member(s) not found in this game or HextechRunes build; dependent features are degraded:\n  {string.Join("\n  ", missing)}");
		}

		LogSharedTargets(harmony);
	}

	private static PatchOutcome Apply(Harmony harmony, Type type, PackPatchAttribute meta, bool declaresTarget)
	{
		if (declaresTarget)
		{
			if (harmony.CreateClassProcessor(type).Patch() is { Count: > 0 })
			{
				return PatchOutcome.Applied;
			}

			return meta.Optional ? PatchOutcome.Skipped : throw new InvalidOperationException("no method was patched");
		}

		MethodInfo apply = type.GetMethod("Apply", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, [typeof(Harmony)])
			?? throw new InvalidOperationException("declares neither [HarmonyPatch] nor static Apply(Harmony)");
		apply.Invoke(null, [harmony]);
		return PatchOutcome.Applied;
	}

	private static Exception Unwrap(Exception exception)
	{
		while (exception is HarmonyException or TargetInvocationException && exception.InnerException is { } inner)
		{
			exception = inner;
		}

		return exception;
	}

	private static void ReportFailure(PackPatchAttribute meta, Exception cause)
	{
		string affected = meta.Hexes.Length == 0 ? string.Empty : $" Affected: {string.Join(", ", meta.Hexes.Select(static hex => hex.Name))}.";
		string message = $"{meta.Id} ({meta.Feature}): {cause.GetType().Name}: {cause.Message}.{affected}";
		if (meta.Optional)
		{
			PackLog.Info(LogTag, $"Optional patch skipped: {message}");
		}
		else
		{
			PackLog.Error(LogTag, $"Patch failed: {message} In multiplayer the results will differ from clients where it applied.");
		}
	}

	private static void LogSharedTargets(Harmony harmony)
	{
		List<string> shared = [];
		List<string> shadowed = [];
		foreach (MethodBase method in harmony.GetPatchedMethods())
		{
			Patches? info = Harmony.GetPatchInfo(method);
			if (info == null)
			{
				continue;
			}

			string target = $"{method.DeclaringType?.FullName}.{method.Name}";
			string[] others = info.Owners.Where(owner => owner != harmony.Id).Order(StringComparer.Ordinal).ToArray();
			if (others.Length == 0)
			{
				continue;
			}

			shared.Add($"{target} <- {string.Join(", ", others)}");
			foreach (Patch other in info.Prefixes.Where(patch => patch.owner != harmony.Id && patch.owner != HextechRunesHarmonyId))
			{
				// 返回 bool 的前缀可能跳过原方法和排在后面的前缀；这里只提示潜在冲突，不代表必然跳过。
				Patch? ours = info.Prefixes.FirstOrDefault(patch => patch.owner == harmony.Id
					&& patch.PatchMethod.ReturnType == typeof(bool)
					&& (patch.priority > other.priority || (patch.priority == other.priority && patch.index < other.index)));
				if (ours != null)
				{
					shadowed.Add($"{target}: {other.owner} runs after {ours.PatchMethod.DeclaringType?.Name}");
				}
			}
		}

		if (shared.Count > 0)
		{
			shared.Sort(StringComparer.Ordinal);
			PackLog.Info(LogTag, $"{shared.Count} patch target(s) shared with other mods:\n  {string.Join("\n  ", shared)}");
		}

		if (shadowed.Count > 0)
		{
			shadowed.Sort(StringComparer.Ordinal);
			PackLog.Warn(LogTag, $"{shadowed.Count} third-party prefix(es) may be skipped by this pack:\n  {string.Join("\n  ", shadowed)}");
		}
	}
}
