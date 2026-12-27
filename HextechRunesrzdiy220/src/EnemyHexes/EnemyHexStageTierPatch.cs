using System.Reflection;
using HarmonyLib;
using HextechRunes;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace HextechRunesrzdiy220;

/// <summary>
/// 敌方海克斯的强度档位（本体 GetMonsterHexStrengthTier）只读 RunState.CurrentActIndex。
/// 但敌方海克斯的启用/选择按“阶段索引”走：GetCurrentStageIndex 会叠加 ActSelectionIndexOffset，
/// 以及地图扩展模组（如集成战略终局临时地图）通过 RegisterExtraActProvider 产生的额外阶段；
/// 这些情况下阶段已进入第 2/3 段甚至更后，CurrentActIndex 仍是原幕，于是自动防御等仍取第一幕数值。
/// 这里以当前幕索引、当前 ActModel.Index、当前阶段索引（以及额外阶段标记）的最大值补足档位（1..3），保留本体已有的强度下限。
/// 普通三幕与“整合运动”这类标准 ActModel（Index 0/1/2）行为不变；额外阶段与阶段错位时取到应有的 2/3 档。
/// </summary>
[PackPatch("shared.enemy-hex-stage-tier", "敌方海克斯按当前阶段/幕取强度档位", Hexes = [typeof(RzdiyHex110Rune), typeof(RzdiyHex165EnemyRune), typeof(RzdiyHex186EnemyRune)])]
internal static class EnemyHexStageTierPatch
{
	private static void Apply(Harmony harmony)
	{
		Type modifierType = typeof(HextechRunesApi).Assembly.GetType("HextechRunes.HextechMayhemModifier", throwOnError: false)
			?? throw new TypeLoadException("HextechRunes.HextechMayhemModifier");
		MethodInfo tier = modifierType.GetMethods(BindingFlags.Instance | BindingFlags.Public)
			.FirstOrDefault(static method => method.Name == "GetMonsterHexStrengthTier" && method.GetParameters().Length == 1)
			?? throw new MissingMethodException(modifierType.FullName, "GetMonsterHexStrengthTier");
		EnemyHexStageTier.Bind(modifierType);

		MethodInfo postfix = typeof(EnemyHexStageTierPatch).GetMethod(nameof(Postfix), BindingFlags.Static | BindingFlags.NonPublic)
			?? throw new MissingMethodException(nameof(EnemyHexStageTierPatch), nameof(Postfix));
		harmony.Patch(tier, postfix: new HarmonyMethod(postfix));

		Patches? info = PatchProcessor.GetPatchInfo(tier);
		if (info == null || !info.Postfixes.Any(patch => patch.PatchMethod == postfix))
		{
			throw new InvalidOperationException("enemy hex stage tier postfix was not installed");
		}
	}

	[HarmonyPostfix]
	private static void Postfix(object __instance, ref int __result)
	{
		try
		{
			int effectiveIndex = EnemyHexStageTier.ResolveEffectiveIndex(__instance, runState: null);
			__result = EnemyHexStageTier.ResolveTier(__result, effectiveIndex);
		}
		catch (Exception ex)
		{
			if (!EnemyHexStageTier.Warned)
			{
				EnemyHexStageTier.Warned = true;
				PackLog.Warn("EnemyHexTier", $"stage tier postfix skipped: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}
}

internal static class EnemyHexStageTier
{
	private static MethodInfo? _stageIndexGetter;
	private static PropertyInfo? _activeRunStateProperty;
	private static MethodInfo? _extraActIdGetter;

	internal static bool Warned { get; set; }

	internal static void Bind(Type modifierType)
	{
		_stageIndexGetter = modifierType.GetMethod("GetCurrentStageIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
			?? throw new MissingMethodException(modifierType.FullName, "GetCurrentStageIndex");
		_activeRunStateProperty = modifierType.GetProperty("ActiveRunState", BindingFlags.Instance | BindingFlags.Public)
			?? throw new MissingMemberException(modifierType.FullName, "ActiveRunState");
		_extraActIdGetter = typeof(HextechRunesApi).Assembly.GetType("HextechRunes.HextechRunesInterop", throwOnError: false)?
			.GetMethod("GetCurrentExtraActId", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
			?? throw new MissingMethodException("HextechRunes.HextechRunesInterop", "GetCurrentExtraActId");
	}

	/// <summary>本体 GetMonsterHexStrengthTier postfix 用：当前修正器的阶段/幕/额外阶段取最大阶段索引。</summary>
	internal static int ResolveEffectiveIndex(object modifier, RunState? runState = null)
	{
		int stageIndex = _stageIndexGetter?.Invoke(modifier, null) is int value ? value : -1;
		runState ??= _activeRunStateProperty?.GetValue(modifier) as RunState;
		return ResolveEffectiveIndex(runState, stageIndex);
	}

	/// <summary>本包自算档位的敌方海克斯（EnemyHexRules.TierValue）用：没有外部修正器对象时按当前局查。</summary>
	internal static int ResolveCurrentTier(IRunState runState)
	{
		int baseline = Math.Clamp(runState.CurrentActIndex + 1, 1, 3);
		try
		{
			int stageIndex = -1;
			if (HextechInternals.GetMayhemModifier(runState) is { } modifier)
			{
				stageIndex = _stageIndexGetter?.Invoke(modifier, null) is int value ? value : -1;
			}

			return ResolveTier(baseline, ResolveEffectiveIndex(runState, stageIndex));
		}
		catch (Exception ex)
		{
			if (!Warned)
			{
				Warned = true;
				PackLog.Warn("EnemyHexTier", $"stage tier fallback to current act: {ex.GetType().Name}: {ex.Message}");
			}

			return baseline;
		}
	}

	private static int ResolveEffectiveIndex(IRunState? runState, int stageIndex)
	{
		int currentActIndex = runState?.CurrentActIndex ?? -1;
		int actModelIndex = runState?.Act?.Index ?? -1;
		int effectiveIndex = Math.Max(stageIndex, Math.Max(currentActIndex, actModelIndex));
		if (runState != null
			&& _extraActIdGetter?.Invoke(null, [runState]) is string extraActId
			&& !string.IsNullOrWhiteSpace(extraActId))
		{
			// 额外阶段（地图扩展的临时阶段/终局地图）在阶段索引尚未激活时也要按最高档；阶段序号至少已是第 4 段。
			effectiveIndex = Math.Max(effectiveIndex, 3);
		}

		return effectiveIndex;
	}

	/// <summary>把本体按 CurrentActIndex 算出的档位（已含强度下限）与当前实际阶段索引合并；阶段索引 0→1 档、1→2 档、2+→3 档。</summary>
	internal static int ResolveTier(int baseline, int effectiveStageIndex)
	{
		int stageTier = Math.Clamp(effectiveStageIndex + 1, 1, 3);
		return Math.Max(Math.Clamp(baseline, 1, 3), stageTier);
	}
}
