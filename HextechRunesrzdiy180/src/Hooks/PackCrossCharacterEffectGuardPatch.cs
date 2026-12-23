using HextechRunesrzdiy180;
using MegaCrit.Sts2.Core.Models.Characters;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;

namespace HextechRunes;

/// <summary>
/// 081/082/083、068、093 可让玩家拿到其他角色的官方海克斯；官方符文的效果方法里常带
/// 「if (!IsSilentPlayer(Owner)) return;」这类归属守卫（原为控制台/其他模组直接塞符文时防误触发）。
/// 跨角色获取后它们会误挡，如基石猎人 BeforeCombatStart 直接 return，表现为「拿到了但效果不生效」。
/// 只对官方那批带额外角色守卫的 effect 方法做 IL transpile：把 HextechRelicBase.IsXPlayer(Player)
/// 换成「原判定为真 || 玩家持有跨角色许可来源(081/082/083/068/093)」。不改 IsAvailableForPlayer 等可用性入口，
/// 因此不改变池筛选、不放开 068 原有流派隔离以外的范围。
/// </summary>
internal static class PackCrossCharacterEffectGuardPatch
{
	private static readonly (string TypeName, string MethodName)[] Targets =
	[
		("BloodArmorRune", "AfterCurrentHpChanged"),
		("BodyguardUpgradeRune", "AfterCardPlayed"),
		("CompensationRune", "ModifyHpLostAfterOsty"),
		("DieForYouRune", "AfterPlayerTurnStart"),
		("FleshAndBoneRune", "BeforeCombatStart"),
		("FleshAndBoneRune", "AfterCombatEnd"),
		("HardBonesRune", "BeforeCombatStart"),
		("KeystoneHunterRune", "BeforeCombatStart"),
		("MakeItMineRune", "AfterPlayerTurnStart"),
		("ScaredStiffRune", "BeforeTurnEnd"),
		("SendThemInRune", "BeforeHandDraw"),
		("ServantMasterRune", "BeforeCombatStart"),
		("ServantMasterRune", "AfterPlayerTurnStart"),
		("SummonForthRune", "BeforeCombatStart"),
		("SwordsmanshipRune", "BeforeCombatStart"),
		("ThoughtOverwriteRune", "AfterObtained")
	];

	private static readonly Dictionary<string, MethodInfo> Replacements = new(StringComparer.Ordinal)
	{
		["IsSilentPlayer"] = typeof(RzdiyCrossCharacterEffectGuard).GetMethod(nameof(RzdiyCrossCharacterEffectGuard.IsSilentPlayerForEffect), BindingFlags.Static | BindingFlags.Public)!,
		["IsIroncladPlayer"] = typeof(RzdiyCrossCharacterEffectGuard).GetMethod(nameof(RzdiyCrossCharacterEffectGuard.IsIroncladPlayerForEffect), BindingFlags.Static | BindingFlags.Public)!,
		["IsDefectPlayer"] = typeof(RzdiyCrossCharacterEffectGuard).GetMethod(nameof(RzdiyCrossCharacterEffectGuard.IsDefectPlayerForEffect), BindingFlags.Static | BindingFlags.Public)!,
		["IsRegentPlayer"] = typeof(RzdiyCrossCharacterEffectGuard).GetMethod(nameof(RzdiyCrossCharacterEffectGuard.IsRegentPlayerForEffect), BindingFlags.Static | BindingFlags.Public)!,
		["IsNecrobinderPlayer"] = typeof(RzdiyCrossCharacterEffectGuard).GetMethod(nameof(RzdiyCrossCharacterEffectGuard.IsNecrobinderPlayerForEffect), BindingFlags.Static | BindingFlags.Public)!,
		["IsFoolPlayer"] = typeof(RzdiyCrossCharacterEffectGuard).GetMethod(nameof(RzdiyCrossCharacterEffectGuard.IsFoolPlayerForEffect), BindingFlags.Static | BindingFlags.Public)!,
		["get_IsRegentOwner"] = typeof(RzdiyCrossCharacterEffectGuard).GetMethod(nameof(RzdiyCrossCharacterEffectGuard.IsRegentOwnerForEffect), BindingFlags.Static | BindingFlags.Public)!
	};

	internal static void Apply(Harmony harmony)
	{
		Assembly official = typeof(HextechRelicBase).Assembly;
		MethodInfo transpiler = typeof(PackCrossCharacterEffectGuardPatch).GetMethod(nameof(Transpiler), BindingFlags.Static | BindingFlags.NonPublic)!;
		int patched = 0;
		int missing = 0;
		foreach ((string typeName, string methodName) in Targets)
		{
			try
			{
				Type? type = official.GetType("HextechRunes." + typeName, throwOnError: false);
				MethodInfo? method = type?.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
					.FirstOrDefault(m => m.Name == methodName);
				if (method == null)
				{
					missing++;
					PackLog.Warn("CrossCharacterEffect", $"Guard target not found: {typeName}.{methodName}");
					continue;
				}

				MethodInfo? target = method;
				AsyncStateMachineAttribute? asyncAttr = method.GetCustomAttribute<AsyncStateMachineAttribute>();
				if (asyncAttr != null)
				{
					target = asyncAttr.StateMachineType.GetMethod("MoveNext", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				}

				if (target == null)
				{
					missing++;
					PackLog.Warn("CrossCharacterEffect", $"No IL target for {typeName}.{methodName}");
					continue;
				}

				harmony.Patch(target, transpiler: new HarmonyMethod(transpiler));
				patched++;
			}
			catch (Exception ex)
			{
				missing++;
				PackLog.Warn("CrossCharacterEffect", $"Guard patch failed for {typeName}.{methodName}: {ex.GetType().Name}: {ex.Message}");
			}
		}

		// round136：旧 Targets 只覆盖 14 类非愚者官方守卫；愚者（0.113+ 新增角色）的 effect 全漏了。
		// 例：RibbitRune.AfterObtained 里 IsFoolPlayer(Owner) 直接 return → 082 跨角色拿「呱？」不换牌。
		// 动态扫描官方程序集所有调用 HextechRelicBase.IsFoolPlayer 的方法（async 自动命中其 MoveNext），
		// 仅跳过 IsAvailable* / 名字含 Available 的可用性入口（不能放开池筛选）。
		int foolPatched = PatchFoolGuardMethods(harmony, official, transpiler);
		PackLog.Info("CrossCharacterEffect", $"Patched {patched}/{Targets.Length} official character-guard effect methods for cross-character rune grants (missing={missing}); Fool guard methods patched={foolPatched}.");
	}

	private static int PatchFoolGuardMethods(Harmony harmony, Assembly official, MethodInfo transpiler)
	{
		try
		{
			MethodInfo? isFool = typeof(HextechRelicBase).GetMethod(
				"IsFoolPlayer",
				BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
				null,
				[typeof(Player)],
				null);
			if (isFool == null)
			{
				PackLog.Warn("CrossCharacterEffect", "HextechRelicBase.IsFoolPlayer not found; Fool effect guard patch skipped.");
				return 0;
			}

			int token = isFool.MetadataToken;
			int patched = 0;
			HashSet<MethodInfo> seen = [];
			foreach (Type type in official.GetTypes())
			{
				if (type.Namespace?.StartsWith("HextechRunes", StringComparison.Ordinal) != true
					|| type.Name.IndexOf("Available", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					continue;
				}

				foreach (MethodInfo method in type.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
				{
					if (method.IsAbstract
						|| method.Name.IndexOf("Available", StringComparison.OrdinalIgnoreCase) >= 0
						|| method.GetMethodBody()?.GetILAsByteArray() is not { } il
						|| !ContainsToken(il, token)
						|| !seen.Add(method))
					{
						continue;
					}

					try
					{
						harmony.Patch(method, transpiler: new HarmonyMethod(transpiler));
						patched++;
					}
					catch (Exception ex)
					{
						PackLog.Warn("CrossCharacterEffect", $"Fool guard patch failed for {type.Name}.{method.Name}: {ex.GetType().Name}: {ex.Message}");
					}
				}
			}

			return patched;
		}
		catch (Exception ex)
		{
			PackLog.Warn("CrossCharacterEffect", $"Fool guard scan failed: {ex.GetType().Name}: {ex.Message}");
			return 0;
		}
	}

	// IL 中 call/callvirt 的 4 字节 metadata token 足够精确（token 在整个模块唯一）；
	// 比逐条解码前缀指令简单，且不会把 ldstr 的偶然相同字节当成调用（概率可忽略）。
	private static bool ContainsToken(byte[] il, int token)
	{
		for (int i = 0; i + 4 <= il.Length; i++)
		{
			if (il[i] == (byte)token && il[i + 1] == (byte)(token >> 8) && il[i + 2] == (byte)(token >> 16) && il[i + 3] == (byte)(token >> 24))
			{
				return true;
			}
		}

		return false;
	}

	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
	{
		List<CodeInstruction> list = instructions.ToList();
		foreach (CodeInstruction instruction in list)
		{
			if ((instruction.opcode != OpCodes.Call && instruction.opcode != OpCodes.Callvirt)
				|| instruction.operand is not MethodInfo called)
			{
				continue;
			}

			if (called.DeclaringType != typeof(HextechRelicBase)) continue;
			if (Replacements.TryGetValue(called.Name, out MethodInfo? replacement))
			{
				instruction.operand = replacement;
			}
		}

		return list;
	}
}

/// <summary>
/// 供上面 transpile 后的官方 effect 方法直接 call 的 public 替代判定。
/// 仅当「原本的角色判定为 false」且玩家持有跨角色许可来源时才放行；仍保留原判定 true 的路径。
/// </summary>
public static class RzdiyCrossCharacterEffectGuard
{
	private static bool HasCrossCharacterPass(Player? player)
	{
		if (player == null) return false;
		try
		{
			return player.GetRelic<RzdiyHex081Rune>() != null
				|| player.GetRelic<RzdiyHex082Rune>() != null
				|| player.GetRelic<RzdiyHex083Rune>() != null
				|| player.GetRelic<RzdiyHex068Rune>() != null
				|| player.GetRelic<RzdiyHex093Rune>() != null;
		}
		catch
		{
			return false;
		}
	}

	private static bool IsCharacter(HextechRelicBase relic, Player? player, Type characterType)
	{
		if (player == null) return false;
		return player.Character.Id == ModelDb.GetId(characterType) || HasCrossCharacterPass(player);
	}

	public static bool IsSilentPlayerForEffect(HextechRelicBase relic, Player player) => IsCharacter(relic, player, typeof(Silent));
	public static bool IsIroncladPlayerForEffect(HextechRelicBase relic, Player player) => IsCharacter(relic, player, typeof(Ironclad));
	public static bool IsDefectPlayerForEffect(HextechRelicBase relic, Player player) => IsCharacter(relic, player, typeof(Defect));
	public static bool IsRegentPlayerForEffect(HextechRelicBase relic, Player player) => IsCharacter(relic, player, typeof(Regent));
	public static bool IsNecrobinderPlayerForEffect(HextechRelicBase relic, Player player) => IsCharacter(relic, player, typeof(Necrobinder));

#if STS2_113_OR_NEWER
	public static bool IsFoolPlayerForEffect(HextechRelicBase relic, Player player) => IsCharacter(relic, player, typeof(Fool));
#else
	public static bool IsFoolPlayerForEffect(HextechRelicBase relic, Player player) => false;
#endif

	public static bool IsRegentOwnerForEffect(HextechRelicBase relic)
	{
		try
		{
			return IsCharacter(relic, relic.Owner, typeof(Regent));
		}
		catch
		{
			return false;
		}
	}
}
