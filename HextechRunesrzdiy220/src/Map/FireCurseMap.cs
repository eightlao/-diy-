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
	/// <summary>本机玩家是否持有我方 117。</summary>
	internal static bool IsPlayerCurseNecklaceActive(IRunState? runState)
	{
		if (runState == null)
		{
			return false;
		}

		Player? localPlayer = LocalContext.GetMe(runState.Players);
		return localPlayer != null && localPlayer.GetRelic<RzdiyHex117Rune>() != null;
	}

	/// <summary>本局是否有敌方 169。</summary>
	internal static bool IsEnemyCurseNecklaceActive(IRunState? runState)
	{
		return EnemyHexState.IsActive<RzdiyHex169EnemyRune>(runState);
	}

	/// <summary>本机是否有我方 117 或敌方 169（不看火堆诅咒开关；旧规则下也隐藏房间类型）。</summary>
	internal static bool IsAnyCurseNecklaceActive(IRunState? runState)
	{
		return IsPlayerCurseNecklaceActive(runState) || IsEnemyCurseNecklaceActive(runState);
	}

	/// <summary>敌方 169 火堆版是否生效：多人以房主开关为准（见 <see cref="FireCurseEnemySync"/>），单机/房主用本机开关。</summary>
	internal static bool IsEnemyCampfireCurseEnabled(IRunState? runState)
	{
		return FireCurseEnemySync.ResolveEnemyFireCurseEnabled(runState);
	}

	/// <summary>本机是否处于火堆诅咒变体：我方 117 看本机开关；敌方 169 看房主同步后的开关。</summary>
	internal static bool IsCampfireCurseActive(IRunState? runState)
	{
		return (FireCurseSettings.Enabled && IsPlayerCurseNecklaceActive(runState))
			|| (IsEnemyCampfireCurseEnabled(runState) && IsEnemyCurseNecklaceActive(runState));
	}

	/// <summary>仅在火堆诅咒开关开启时，清除本机玩家在地图上画的字迹（含联机同步）。</summary>
	internal static void ClearLocalDrawingsIfEnabled(string source)
	{
		if (FireCurseSettings.Enabled)
		{
			ClearLocalDrawings(source);
		}
	}

	/// <summary>
	/// 立即刷新地图上已创建节点的图标/状态。控制台或其它模组在打开地图时补发/移除诅咒项链时，
	/// 节点不会自动重跑 UpdateIcon；这里主动重算，使「只保留火堆可见 / 全部未知」立刻生效。
	/// </summary>
	internal static void RefreshLocalMapPointVisuals(string source)
	{
		try
		{
			NMapScreen? screen = NMapScreen.Instance;
			if (screen == null || !GodotObject.IsInstanceValid(screen))
			{
				PackLog.Info("FireCurse", $"refresh map point visuals skipped ({source}): map screen not ready");
				return;
			}

			screen.RefreshAllPointVisuals();
			PackLog.Info("FireCurse", $"refreshed local map point visuals ({source})");
		}
		catch (Exception ex)
		{
			PackLog.Warn("FireCurse", $"refresh map point visuals failed ({source}): {ex.GetType().Name}: {ex.Message}");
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
