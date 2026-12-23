using MegaCrit.Sts2.Core.Models.Characters;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;

namespace HextechRunesrzdiy180;

/// <summary>
/// 本体的角色专属海克斯在效果开头检查“持有者是不是该角色”，跨角色拿到后会直接返回、没有效果。
/// 这里把效果方法里的检查换成 <see cref="CrossCharacterGuard"/>：持有跨角色来源的玩家也算通过。
/// </summary>
/// <remarks>
/// 检查写在方法体中间，前缀和后缀都够不到，只能改 IL；改动只是替换被调用的方法，不增删指令。
/// 可用性入口（<c>IsAvailable*</c>）不在范围内，候选池的筛选不受影响。
/// </remarks>
[PackPatch("shared.cross-character-guards", "跨角色获得的本体海克斯", Hexes =
[
	typeof(RzdiyHex068Rune), typeof(RzdiyHex081Rune), typeof(RzdiyHex082Rune), typeof(RzdiyHex083Rune), typeof(RzdiyHex093Rune)
])]
internal static class CrossCharacterGuardPatch
{
	private const BindingFlags DeclaredMembers =
		BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

	private static readonly (Type Hex, string Method)[] GuardedEffects =
	[
		(typeof(BloodArmorRune), nameof(BloodArmorRune.AfterCurrentHpChanged)),
		(typeof(BodyguardUpgradeRune), nameof(BodyguardUpgradeRune.AfterCardPlayed)),
		(typeof(CompensationRune), nameof(CompensationRune.ModifyHpLostAfterOsty)),
		(typeof(DieForYouRune), nameof(DieForYouRune.AfterPlayerTurnStart)),
		(typeof(FleshAndBoneRune), nameof(FleshAndBoneRune.BeforeCombatStart)),
		(typeof(FleshAndBoneRune), nameof(FleshAndBoneRune.AfterCombatEnd)),
		(typeof(HardBonesRune), nameof(HardBonesRune.BeforeCombatStart)),
		(typeof(KeystoneHunterRune), nameof(KeystoneHunterRune.BeforeCombatStart)),
		(typeof(MakeItMineRune), nameof(MakeItMineRune.AfterPlayerTurnStart)),
		(typeof(ScaredStiffRune), nameof(ScaredStiffRune.BeforeTurnEnd)),
		(typeof(SendThemInRune), nameof(SendThemInRune.BeforeHandDraw)),
		(typeof(ServantMasterRune), nameof(ServantMasterRune.BeforeCombatStart)),
		(typeof(ServantMasterRune), nameof(ServantMasterRune.AfterPlayerTurnStart)),
		(typeof(SummonForthRune), nameof(SummonForthRune.BeforeCombatStart)),
		(typeof(SwordsmanshipRune), nameof(SwordsmanshipRune.BeforeCombatStart)),
		(typeof(ThoughtOverwriteRune), nameof(ThoughtOverwriteRune.AfterObtained))
	];

	private static readonly Dictionary<string, MethodInfo> Replacements = new(StringComparer.Ordinal)
	{
		["IsIroncladPlayer"] = Replacement(nameof(CrossCharacterGuard.IsIroncladOrUnlocked)),
		["IsSilentPlayer"] = Replacement(nameof(CrossCharacterGuard.IsSilentOrUnlocked)),
		["IsDefectPlayer"] = Replacement(nameof(CrossCharacterGuard.IsDefectOrUnlocked)),
		["IsRegentPlayer"] = Replacement(nameof(CrossCharacterGuard.IsRegentOrUnlocked)),
		["IsNecrobinderPlayer"] = Replacement(nameof(CrossCharacterGuard.IsNecrobinderOrUnlocked)),
		["IsFoolPlayer"] = Replacement(nameof(CrossCharacterGuard.IsFoolOrUnlocked)),
		["get_IsRegentOwner"] = Replacement(nameof(CrossCharacterGuard.IsRegentOwnerOrUnlocked))
	};

	private static void Apply(Harmony harmony)
	{
		HarmonyMethod transpiler = new(typeof(CrossCharacterGuardPatch), nameof(ReplaceGuards));
		List<string> failures = [];
		foreach ((Type hex, string name) in GuardedEffects)
		{
			string id = $"{hex.Name}.{name}";
			try
			{
				MethodInfo method = hex.GetMethods(DeclaredMembers).Single(candidate => candidate.Name == name);
				harmony.Patch(GetBody(method), transpiler: transpiler);
			}
			catch (Exception ex)
			{
				failures.Add($"{id} ({ex.GetType().Name}: {ex.Message})");
			}
		}

		foreach (MethodInfo method in FindFoolGuardedMethods())
		{
			try
			{
				harmony.Patch(method, transpiler: transpiler);
			}
			catch (Exception ex)
			{
				failures.Add($"{method.DeclaringType?.Name}.{method.Name} ({ex.GetType().Name}: {ex.Message})");
			}
		}

		if (failures.Count > 0)
		{
			throw new InvalidOperationException($"{failures.Count} guarded effect(s) not patched: {string.Join("; ", failures)}");
		}
	}

	private static MethodInfo Replacement(string name) => typeof(CrossCharacterGuard).GetMethod(name)!;

	// 异步方法的正文在编译器生成的状态机里。
	private static MethodInfo GetBody(MethodInfo method)
	{
		return method.GetCustomAttribute<AsyncStateMachineAttribute>() is { } attribute
			? attribute.StateMachineType.GetMethod("MoveNext", DeclaredMembers)!
			: method;
	}

	/// <summary>愚者海克斯数量多且仍在增加，不逐个列出，按“是否调用 IsFoolPlayer”从本体里找。</summary>
	private static IEnumerable<MethodInfo> FindFoolGuardedMethods()
	{
		MethodInfo isFoolPlayer = PackReflection.Method(typeof(HextechRelicBase), "IsFoolPlayer", typeof(Player))
			?? throw new MissingMethodException(nameof(HextechRelicBase), "IsFoolPlayer");
		byte[] token = BitConverter.GetBytes(isFoolPlayer.MetadataToken);
		return typeof(HextechRelicBase).Assembly.GetTypes()
			.Where(static type => !IsAvailabilityMember(type.Name))
			.SelectMany(static type => type.GetMethods(DeclaredMembers))
			.Where(method => !method.IsAbstract
				&& !IsAvailabilityMember(method.Name)
				&& method.GetMethodBody()?.GetILAsByteArray() is { } il
				&& il.AsSpan().IndexOf(token) >= 0);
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

	private static bool IsOrUnlocked<TCharacter>(Player? player) where TCharacter : CharacterModel
	{
		return player != null
			&& (player.Character is TCharacter
				|| CrossCharacterHexes.HasUnlock(player)
				|| player.GetRelic<RzdiyHex068Rune>() != null
				|| player.GetRelic<RzdiyHex093Rune>() != null);
	}
}
