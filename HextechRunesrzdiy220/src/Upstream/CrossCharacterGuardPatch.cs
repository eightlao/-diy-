using MegaCrit.Sts2.Core.Models.Characters;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;

namespace HextechRunesrzdiy220;

/// <summary>
/// 本体的角色专属海克斯在效果开头检查“持有者是不是该角色”，跨角色拿到后会直接返回、没有效果。
/// 这里动态扫描本体 HextechRelicBase 派生类型里所有调用角色守卫的方法，把检查换成 <see cref="CrossCharacterGuard"/>：
/// 持有跨角色来源的玩家也算通过。以后本体新增同类守卫会自动覆盖，不再依赖手写清单。
/// </summary>
/// <remarks>
/// 检查写在方法体中间，前缀和后缀都够不到，只能改 IL；改动只是替换被调用的方法，不增删指令。
/// 可用性入口（<c>IsAvailable*</c>）不在范围内，候选池的筛选不受影响；扫描只限本体的符文/锻造器类型
/// （声明类型链上有 <see cref="HextechRelicBase"/>），不碰无关类型。
/// </remarks>
[PackPatch("shared.cross-character-guards", "跨角色获得的本体海克斯", Hexes =
[
	typeof(RzdiyHex068Rune), typeof(RzdiyHex081Rune), typeof(RzdiyHex082Rune), typeof(RzdiyHex083Rune), typeof(RzdiyHex093Rune)
])]
internal static class CrossCharacterGuardPatch
{
	private const BindingFlags DeclaredMembers =
		BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

	// 键是 HextechRelicBase 上声明的角色守卫方法名（含属性 getter），值是我们的放行版。
	private static readonly Dictionary<string, MethodInfo> Replacements = new(StringComparer.Ordinal)
	{
		["IsIroncladPlayer"] = Replacement(nameof(CrossCharacterGuard.IsIroncladOrUnlocked)),
		["IsSilentPlayer"] = Replacement(nameof(CrossCharacterGuard.IsSilentOrUnlocked)),
		["IsDefectPlayer"] = Replacement(nameof(CrossCharacterGuard.IsDefectOrUnlocked)),
		["IsRegentPlayer"] = Replacement(nameof(CrossCharacterGuard.IsRegentOrUnlocked)),
		["IsNecrobinderPlayer"] = Replacement(nameof(CrossCharacterGuard.IsNecrobinderOrUnlocked)),
		["IsFoolPlayer"] = Replacement(nameof(CrossCharacterGuard.IsFoolOrUnlocked)),
		["get_IsRegentOwner"] = Replacement(nameof(CrossCharacterGuard.IsRegentOwnerOrUnlocked)),
		["get_IsDefectOwner"] = Replacement(nameof(CrossCharacterGuard.IsDefectOwnerOrUnlocked))
	};

	private static readonly MethodInfo[] Guards = Replacements.Keys
		.Select(static name => typeof(HextechRelicBase).GetMethod(name, DeclaredMembers)
			?? throw new MissingMethodException(nameof(HextechRelicBase), name))
		.ToArray();

	/// <summary>动态找出本体里调用角色守卫的效果方法（async 自动落到状态机的 MoveNext）。</summary>
	private static IEnumerable<MethodInfo> FindGuardedEffectMethods()
	{
		Assembly official = typeof(HextechRelicBase).Assembly;
		int[] tokens = Guards.Select(static guard => guard.MetadataToken).ToArray();
		foreach (Type type in official.GetTypes())
		{
			if (!IsInRelicScope(type) || IsAvailabilityMember(type.Name))
			{
				continue;
			}

			foreach (MethodInfo method in type.GetMethods(DeclaredMembers))
			{
				if (method.IsAbstract
					|| IsAvailabilityMember(method.Name)
					|| method.GetMethodBody()?.GetILAsByteArray() is not { } il
					|| !tokens.Any(token => il.AsSpan().IndexOf(BitConverter.GetBytes(token)) >= 0))
				{
					continue;
				}

				yield return method;
			}
		}
	}

	// 只扫本体 HextechRelicBase 的派生类型（含编译器生成的状态机等嵌套类型）；不碰 HextechCatalog 等无关类型。
	private static bool IsInRelicScope(Type type)
	{
		for (Type? current = type; current != null; current = current.DeclaringType)
		{
			if (typeof(HextechRelicBase).IsAssignableFrom(current))
			{
				return true;
			}
		}

		return false;
	}

	private static void Apply(Harmony harmony)
	{
		HarmonyMethod transpiler = new(typeof(CrossCharacterGuardPatch), nameof(ReplaceGuards));
		List<MethodInfo> targets = FindGuardedEffectMethods().ToList();
		List<string> failures = [];
		HashSet<MethodInfo> patched = [];
		foreach (MethodInfo method in targets)
		{
			try
			{
				harmony.Patch(method, transpiler: transpiler);
				patched.Add(method);
			}
			catch (Exception ex)
			{
				failures.Add($"{Describe(method)} ({ex.GetType().Name}: {ex.Message})");
			}
		}

		// 逐方法确认替换真的发生：transpiler 是“找不到就什么都不改”，只靠不抛异常会静默漏掉。
		HashSet<string> guardNames = Guards.Select(static guard => guard.Name).ToHashSet(StringComparer.Ordinal);
		int replacedSites = 0;
		foreach (MethodInfo method in patched)
		{
			try
			{
				List<CodeInstruction> instructions = PatchProcessor.GetCurrentInstructions(method);
				int replaced = instructions.Count(static instruction => instruction.operand is MethodInfo { DeclaringType: var declaring }
					&& declaring == typeof(CrossCharacterGuard));
				int remaining = instructions.Count(instruction => instruction.operand is MethodInfo called
					&& called.DeclaringType == typeof(HextechRelicBase)
					&& guardNames.Contains(called.Name));
				if (replaced == 0 || remaining > 0)
				{
					failures.Add($"{Describe(method)} (replaced={replaced}, remaining={remaining})");
					continue;
				}

				replacedSites += replaced;
			}
			catch (Exception ex)
			{
				failures.Add($"{Describe(method)} verify failed ({ex.GetType().Name}: {ex.Message})");
			}
		}

		if (failures.Count > 0)
		{
			throw new InvalidOperationException($"{failures.Count} character-guard effect target(s) not patched: {string.Join("; ", failures)}");
		}

		PackLog.Info("CrossCharacter", $"Patched {patched.Count} character-guard effect method(s) across HextechRunes relics/forges, {replacedSites} call site(s) replaced.");
	}

	private static MethodInfo Replacement(string name) => typeof(CrossCharacterGuard).GetMethod(name)!;

	private static string Describe(MethodBase method) => $"{method.DeclaringType?.FullName}.{method.Name}";

	// 异步方法的正文在编译器生成的状态机里。
	private static MethodInfo GetBody(MethodInfo method)
	{
		return method.GetCustomAttribute<AsyncStateMachineAttribute>() is { } attribute
			? attribute.StateMachineType.GetMethod("MoveNext", DeclaredMembers)!
			: method;
	}

	// 异步的可用性方法会生成名字带原方法名的状态机类型，因此类型名和方法名都要看。
	private static bool IsAvailabilityMember(string name) => name.Contains("Available", StringComparison.OrdinalIgnoreCase);

	private static IEnumerable<CodeInstruction> ReplaceGuards(IEnumerable<CodeInstruction> instructions)
	{
		foreach (CodeInstruction instruction in instructions)
		{
			if ((instruction.opcode == OpCodes.Call || instruction.opcode == OpCodes.Callvirt)
				&& instruction.operand is MethodInfo called
				&& called.DeclaringType == typeof(HextechRelicBase)
				&& Replacements.TryGetValue(called.Name, out MethodInfo? replacement))
			{
				instruction.operand = replacement;
			}

			yield return instruction;
		}
	}
}

/// <summary>
/// 替换后的角色检查，由改写过的本体方法直接调用，因此必须是 public，参数也要与原方法一致（第一个参数是原来的实例）。
/// </summary>
public static class CrossCharacterGuard
{
	public static bool IsIroncladOrUnlocked(HextechRelicBase relic, Player? player) => IsOrUnlocked<Ironclad>(player);

	public static bool IsSilentOrUnlocked(HextechRelicBase relic, Player? player) => IsOrUnlocked<Silent>(player);

	public static bool IsDefectOrUnlocked(HextechRelicBase relic, Player? player) => IsOrUnlocked<Defect>(player);

	public static bool IsRegentOrUnlocked(HextechRelicBase relic, Player? player) => IsOrUnlocked<Regent>(player);

	public static bool IsNecrobinderOrUnlocked(HextechRelicBase relic, Player? player) => IsOrUnlocked<Necrobinder>(player);

	public static bool IsFoolOrUnlocked(HextechRelicBase relic, Player? player) => IsOrUnlocked<Fool>(player);

	// 规范模型没有持有者，访问 Owner 会抛异常。
	public static bool IsRegentOwnerOrUnlocked(HextechRelicBase relic) => !relic.IsCanonical && IsOrUnlocked<Regent>(relic.Owner);

	public static bool IsDefectOwnerOrUnlocked(HextechRelicBase relic) => !relic.IsCanonical && IsOrUnlocked<Defect>(relic.Owner);

	/// <summary>持有任一跨角色解锁来源（棱镜碎片/棱光残块/多彩结晶/创造与匕首/弑神者）。</summary>
	public static bool IsCrossCharacterUnlocked(Player? player)
	{
		return player != null
			&& (CrossCharacterHexes.HasUnlock(player)
				|| player.GetRelic<RzdiyHex068Rune>() != null
				|| player.GetRelic<RzdiyHex093Rune>() != null);
	}

	private static bool IsOrUnlocked<TCharacter>(Player? player) where TCharacter : CharacterModel
	{
		return player != null
			&& (player.Character is TCharacter || IsCrossCharacterUnlocked(player));
	}

}
