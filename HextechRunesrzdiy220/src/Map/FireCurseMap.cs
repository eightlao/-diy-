using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Runs;

namespace HextechRunesrzdiy220;

/// <summary>「火堆诅咒」开关开启时的地图规则：只保留休息处（火堆）可见；屏蔽图例高亮；选择诅咒项链后清除本机字迹。</summary>
/// <remarks>只影响本机画面/本机玩家字迹，不改变能量上限等战斗效果，也不写入运行配置快照。</remarks>
internal static class FireCurseMap
{
	/// <summary>本机是否处于火堆诅咒变体：开关开启，且本机有我方 117 或本局有敌方 169。</summary>
	internal static bool IsCampfireCurseActive(IRunState? runState)
	{
		if (!FireCurseSettings.Enabled || runState == null)
		{
			return false;
		}

		Player? localPlayer = LocalContext.GetMe(runState.Players);
		return (localPlayer != null && localPlayer.GetRelic<RzdiyHex117Rune>() != null)
			|| EnemyHexState.IsActive<RzdiyHex169EnemyRune>(runState);
	}

	/// <summary>仅在火堆诅咒开关开启时，清除本机玩家在地图上画的字迹（含联机同步）。</summary>
	internal static void ClearLocalDrawingsIfEnabled(string source)
	{
		if (FireCurseSettings.Enabled)
		{
			ClearLocalDrawings(source);
		}
	}

	internal static void ClearLocalDrawings(string source)
	{
		try
		{
			NMapDrawings? drawings = NMapScreen.Instance?.Drawings;
			if (drawings == null || !GodotObject.IsInstanceValid(drawings))
			{
				PackLog.Info("FireCurse", $"clear map drawings skipped ({source}): map screen not ready");
				return;
			}

			// 只清本机玩家自己的线；会通过 ClearMapDrawingsMessage 通知联机其他端。
			drawings.ClearDrawnLinesLocal();
			PackLog.Info("FireCurse", $"cleared local player map drawings ({source})");
		}
		catch (Exception ex)
		{
			PackLog.Warn("FireCurse", $"clear map drawings failed ({source}): {ex.GetType().Name}: {ex.Message}");
		}
	}
}
