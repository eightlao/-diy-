using System.Reflection;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Runs;

namespace HextechRunesrzdiy220;

/// <summary>火堆诅咒：地图右侧图例悬停时，不再高亮隐藏的房间节点（休息处仍可高亮）。</summary>
[HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen.HighlightPointType))]
[PackPatch("shared.fire-curse.legend-highlight", "火堆诅咒：屏蔽地图图例高亮", Optional = true)]
internal static class FireCurseLegendHighlightPatch
{
	[HarmonyPrefix]
	[HarmonyPriority(Priority.Low)]
	private static bool Prefix(MapPointType pointType)
	{
		try
		{
			IRunState? runState = RunManager.Instance?.DebugOnlyGetState();
			return FireCurseRules.IsLegendHighlightAllowed(pointType, FireCurseMap.IsCampfireCurseActive(runState));
		}
		catch (Exception ex)
		{
			PackLog.Warn("FireCurse", $"legend highlight prefix failed: {ex.GetType().Name}: {ex.Message}");
			return true;
		}
	}
}

/// <summary>火堆诅咒：敌方诅咒项链在本幕落定时若为新激活，清除本机玩家的地图字迹。</summary>
[HarmonyPatch]
[PackPatch("enemy-hex.rzdiy-169.fire-curse-drawings", "火堆诅咒：选择敌方诅咒项链后清除地图字迹", Hexes = [typeof(RzdiyHex169EnemyRune)], Optional = true)]
internal static class FireCurseEnemySelectionPatch
{
	[HarmonyTargetMethod]
	private static MethodBase? Target() => HextechInternals.SetMonsterHexesForAct;

	[HarmonyPrefix]
	private static void Prefix(out bool __state)
	{
		__state = FireCurseSettings.Enabled
			&& EnemyHexState.IsActive<RzdiyHex169EnemyRune>(RunManager.Instance?.DebugOnlyGetState());
	}

	[HarmonyPostfix]
	private static void Postfix(bool __state)
	{
		try
		{
			IRunState? runState = RunManager.Instance?.DebugOnlyGetState();
			bool isActiveAfter = EnemyHexState.IsActive<RzdiyHex169EnemyRune>(runState);
			if (FireCurseRules.ShouldClearDrawingsForEnemySelection(FireCurseSettings.Enabled, __state, isActiveAfter))
			{
				FireCurseMap.ClearLocalDrawings("enemy-hex-169-selected");
			}
		}
		catch (Exception ex)
		{
			PackLog.Warn("FireCurse", $"enemy curse selection clear failed: {ex.GetType().Name}: {ex.Message}");
		}
	}
}
