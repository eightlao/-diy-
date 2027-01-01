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
		__state = EnemyHexState.IsActive<RzdiyHex169EnemyRune>(RunManager.Instance?.DebugOnlyGetState());
	}

	[HarmonyPostfix]
	private static void Postfix(bool __state)
	{
		try
		{
			IRunState? runState = RunManager.Instance?.DebugOnlyGetState();
			bool isActiveAfter = EnemyHexState.IsActive<RzdiyHex169EnemyRune>(runState);
			if (FireCurseRules.ShouldClearDrawingsForEnemySelection(FireCurseMap.IsEnemyCampfireCurseEnabled(runState), __state, isActiveAfter))
			{
				FireCurseMap.ClearLocalDrawings("enemy-hex-169-selected");
			}
			if (__state != isActiveAfter)
			{
				// 控制台/事件切换敌方诅咒项链时，让已打开的地图立刻按新状态重绘。
				FireCurseMap.RefreshLocalMapPointVisuals("enemy-hex-169-changed");
			}
		}
		catch (Exception ex)
		{
			PackLog.Warn("FireCurse", $"enemy curse selection clear failed: {ex.GetType().Name}: {ex.Message}");
		}
	}
}

/// <summary>火堆诅咒/诅咒项链：每次打开地图时按当前敌我诅咒状态刷新节点图标，兼容控制台或其它模组补发/移除遗物。</summary>
[HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen.Open))]
[PackPatch("shared.fire-curse.map-open-refresh", "火堆诅咒/诅咒项链：打开地图时刷新房间图标", Optional = true)]
internal static class FireCurseMapOpenRefreshPatch
{
	[HarmonyPostfix]
	private static void Postfix()
	{
		try
		{
			IRunState? runState = RunManager.Instance?.DebugOnlyGetState();
			if (FireCurseMap.IsAnyCurseNecklaceActive(runState))
			{
				string refreshKey = FireCurseMap.BuildMapOpenRefreshKey(runState);
				if (FireCurseMap.TryMarkMapOpenRefreshed(refreshKey))
				{
					FireCurseMap.RefreshLocalMapPointVisuals("map-open");
				}
			}
		}
		catch (Exception ex)
		{
			PackLog.Warn("FireCurse", $"map open refresh failed: {ex.GetType().Name}: {ex.Message}");
		}
	}
}
