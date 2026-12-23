namespace HextechRunesrzdiy180;

/// <summary>
/// 一幕的海克斯全部选定之后本包要补做的事。全部放在这一个补丁里按固定次序执行，最后只存一次档。
/// </summary>
/// <remarks>
/// 接在本体流程返回的任务后面，本体会等它结束，因此联机各端在同一时刻完成，读档重进也不会重做
/// （已选定的幕次本体不再走这条流程）。
/// </remarks>
[HarmonyPatch]
[PackPatch("shared.stage-completion", "偏差认知（敌方）、地图类海克斯", Hexes =
[
	typeof(RzdiyHex035Rune), typeof(RareTreasureRune), typeof(RapidHuntRune), typeof(ExplorerRune), typeof(RzdiyHex062Rune), typeof(RzdiyHex115Rune)
])]
internal static class StageCompletionPatch
{
	private const string LogTag = "StageCompletion";

	[HarmonyTargetMethod]
	private static MethodBase? TargetMethod() => HextechInternals.CompleteStage;

	// 会话和修饰器都是本体的内部类型，只能按位置取参。
	[HarmonyPostfix]
	private static void Postfix(object __0, object __1, int __2, ref Task __result)
	{
		if (HextechInternals.GetStageSessionRun(__0) is { } runState)
		{
			__result = RunAfterAsync(__result, runState, __1, __2);
		}
	}

	private static async Task RunAfterAsync(Task original, RunState runState, object modifier, int actIndex)
	{
		await original;
		if (!IsCurrentRun(runState))
		{
			return;
		}

		bool changed = await RunStepAsync("biased-cognition", () => RzdiyHex036EnemyPower.TransformOnAcquisitionAsync(runState, modifier, actIndex));
		if (runState.CurrentActIndex == actIndex)
		{
			changed |= await RunStepAsync("map-refresh", () => MapAugmentation.RefreshCurrentActAsync(runState));
		}

		if (changed && IsCurrentRun(runState))
		{
			await PackSave.SaveRunAsync(runState);
		}
	}

	// 一步失败不能让选择流程卡在半路，记录后继续下一步。
	private static async Task<bool> RunStepAsync(string name, Func<Task<bool>> step)
	{
		try
		{
			return await step();
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			PackLog.Error(LogTag, $"Step '{name}' failed: {ex}");
			return false;
		}
	}

	private static bool IsCurrentRun(RunState runState)
	{
		RunManager runManager = RunManager.Instance;
		return ReferenceEquals(runManager.DebugOnlyGetState(), runState) && !runManager.IsCleaningUp;
	}
}
