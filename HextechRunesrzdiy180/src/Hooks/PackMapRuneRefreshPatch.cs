using System.Reflection;
using HarmonyLib;
using HextechRunesrzdiy180;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;

namespace HextechRunes;

/// <summary>
/// 海克斯选择发生在本幕地图生成之后。选到地图类海克斯（稀世珍宝/极速追杀/探索者）且仍在出生点时，
/// 旧版改版本体在 HextechRuneSelectionCoordinator.CompleteStageAsync 里调用了
/// HextechMapAugmentation.RefreshCurrentActMapIfNeededAsync 同 seed 重生本幕地图。
/// 独立包没有改官方 coordinator，所以这里给 CompleteStageAsync 加 postfix，补回那次刷新 + 存档。
/// 原有地图钩子（RareTreasureRune.ModifyGeneratedMap 等）本身没有丢失。
/// </summary>
internal static class PackMapRuneRefreshPatch
{
	internal static void Apply(Harmony harmony)
	{
		Type? coordinator = typeof(HextechRelicBase).Assembly.GetType("HextechRunes.HextechRuneSelectionCoordinator");
		MethodInfo? complete = coordinator?
			.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
			.FirstOrDefault(static m => m.Name == "CompleteStageAsync" && m.GetParameters().Length == 4);
		if (complete == null)
		{
			PackLog.Warn("MapRefresh", "CompleteStageAsync not found; current-act map refresh after map-rune choice is NOT installed.");
			return;
		}

		harmony.Patch(complete, postfix: new HarmonyMethod(typeof(PackMapRuneRefreshPatch).GetMethod(nameof(Postfix), BindingFlags.Static | BindingFlags.NonPublic)!));
		PackLog.Info("MapRefresh", "Installed current-act map refresh after hextech selection.");
	}

	// 0.11.0：CompleteStageAsync 第一参由 RunState 改成 StageSelectionSession（其 Run 属性仍是同一个 RunState）。
	// 用 __0/__2 按位置接参，再反射读 Run：不引用本体 internal 嵌套类型，也不依赖原方法参数名。
	private static void Postfix(object? __0, int __2, ref Task __result)
	{
		RunState? runState = GetSessionRun(__0);
		if (runState == null)
		{
			return;
		}

		__result = AfterSelectionAsync(__result, runState, __2);
	}

	/// <summary>0.11.0 CompleteStageAsync 的 StageSelectionSession.Run（反射，避免引用本体 internal 类型）。</summary>
	internal static RunState? GetSessionRun(object? session)
	{
		return session?.GetType()
			.GetProperty("Run", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?
			.GetValue(session) as RunState;
	}

	private static async Task AfterSelectionAsync(Task original, RunState runState, int actIndex)
	{
		await original;
		if (!HextechMapAugmentation.HasAnyMapRune(runState)) return;

		await HextechMapAugmentation.RefreshCurrentActMapIfNeededAsync(runState, actIndex);
		try
		{
			AbstractRoom? preFinished = runState.CurrentRoom is EventRoom { IsPreFinished: true } ? runState.CurrentRoom : null;
			await SaveManager.Instance.SaveRun(preFinished, saveProgress: false);
		}
		catch (Exception ex)
		{
			PackLog.Warn("MapRefresh", $"Save after current-act map refresh failed: {ex.GetType().Name}: {ex.Message}");
		}
	}
}
