using MegaCrit.Sts2.Core.Map;

namespace HextechRunesrzdiy220;

/// <summary>「火堆诅咒」的纯规则（不依赖 RunState，便于单测）：谁应隐藏、图例是否允许高亮、何时清字迹。</summary>
internal static class FireCurseRules
{
	/// <summary>火堆诅咒开启时休息处（火堆）保持可见；关闭时沿用旧规则（全部隐藏）。</summary>
	internal static bool ShouldHideNormalMapPointByPlayerCurse(MapPointType pointType, bool campfireCurseEnabled)
	{
		return !campfireCurseEnabled || pointType != MapPointType.RestSite;
	}

	/// <summary>敌方诅咒项链：关闭时沿用旧的距离规则；开启时无视距离，只隐藏非休息处。</summary>
	internal static bool ShouldHideNormalMapPointByEnemyCurse(MapPointType pointType, bool campfireCurseEnabled, int pointRow, int currentRow, int visibleRowLimit)
	{
		return campfireCurseEnabled
			? pointType != MapPointType.RestSite
			: pointRow - currentRow > visibleRowLimit;
	}

	/// <summary>火堆诅咒生效时，地图右侧图例只允许继续高亮休息处（以及用于清除高亮的 Unassigned）。</summary>
	internal static bool IsLegendHighlightAllowed(MapPointType pointType, bool campfireCurseActive)
	{
		return !campfireCurseActive || pointType is MapPointType.RestSite or MapPointType.Unassigned;
	}

	/// <summary>敌方诅咒项链在本次落定中从“未激活”变为“激活”时，才清除本机玩家字迹。</summary>
	internal static bool ShouldClearDrawingsForEnemySelection(bool settingEnabled, bool wasActiveBefore, bool isActiveAfter)
	{
		return settingEnabled && !wasActiveBefore && isActiveAfter;
	}
}
