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
	// 地图打开时的完整刷新会重建/刷新所有地图节点并抢焦点；只在「局/幕/火堆诅咒状态」变化后刷新一次，
	// 避免每次打开地图都触发全图节点与提示链（进入房间时的原生节点清理更稳）。
	private static string? _lastMapOpenRefreshKey;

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

	/// <summary>构造地图打开时的刷新签名：种子、幕、敌我诅咒项链、火堆开关；签名不变时不重复全图刷新。</summary>
	internal static string BuildMapOpenRefreshKey(IRunState? runState)
	{
		if (runState == null)
		{
			return "none";
		}

		return string.Join("|",
			runState.Rng.StringSeed,
			runState.CurrentActIndex.ToString(),
			IsPlayerCurseNecklaceActive(runState) ? "p1" : "p0",
			IsEnemyCurseNecklaceActive(runState) ? "e1" : "e0",
			FireCurseSettings.Enabled ? "c1" : "c0",
			IsEnemyCampfireCurseEnabled(runState) ? "h1" : "h0");
	}

	/// <summary>纯比较规则：只有签名变化才算新的地图打开状态（便于离线回归）。</summary>
	internal static bool IsNewMapOpenRefreshKey(string? previousKey, string currentKey)
	{
		return !string.Equals(previousKey, currentKey, StringComparison.Ordinal);
	}

	/// <summary>记录并判断本次地图打开是否需要全图刷新；首次或状态变化返回 true，重复打开返回 false。</summary>
	internal static bool TryMarkMapOpenRefreshed(string currentKey)
	{
		if (!IsNewMapOpenRefreshKey(_lastMapOpenRefreshKey, currentKey))
		{
			return false;
		}

		_lastMapOpenRefreshKey = currentKey;
		return true;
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
			if (screen == null || !GodotObject.IsInstanceValid(screen) || screen.IsQueuedForDeletion() || !screen.IsInsideTree())
			{
				PackLog.Info("FireCurse", $"refresh map point visuals skipped ({source}): map screen not ready or leaving tree");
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
