using MegaCrit.Sts2.Core.Entities.Models;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.Multiplayer.Game;

namespace HextechRunesrzdiy220;

/// <summary>
/// 多人时敌方「诅咒项链」（169）火堆版开关以房主为准：
/// 房主在每幕 act-roll 完成后，用同一个 choiceId 追加一条 PlayerChoiceResult.Index（0/1）；
/// 客户端监听 PlayerChoiceReceived，只认本次 act-roll 的房主 + choiceId + Index 载荷。
/// 不新增 choiceId、不改既有载荷格式：旧版客户端会忽略这条多余消息，互不阻塞；旧版房主不发时客户端回退本机开关。
/// 我方 117 与图例/字迹仍按各端本机开关；这里只服务敌方 169 的隐藏规则与描述。
/// </summary>
internal static class FireCurseEnemySync
{
	private const string LogTag = "FireCurse";

	private static readonly object Gate = new();
	private static PlayerChoiceSynchronizer? _subscribed;
	private static bool _hasExpected;
	private static ulong _expectedSenderNetId;
	private static uint _expectedChoiceId;
	private static RunState? _trackedRun;
	private static bool? _hostEnabled;

	/// <summary>敌方 169 当前应采用的火堆诅咒开关：单机/房主用本机值；客户端用本幕 act-roll 收到的房主值（未收到时回退本机值）。</summary>
	internal static bool ResolveEnemyFireCurseEnabled(IRunState? runState)
	{
		RunManager? manager = RunManager.Instance;
		if (runState is not RunState run || manager == null || manager.NetService?.Type != NetGameType.Client)
		{
			return FireCurseSettings.Enabled;
		}

		bool hasHostValue;
		bool hostValue;
		lock (Gate)
		{
			hasHostValue = ReferenceEquals(_trackedRun, run) && _hostEnabled.HasValue;
			hostValue = _hostEnabled.GetValueOrDefault();
		}

		return ChooseEnemyFireCurse(isClient: true, hasHostValue, hostValue, FireCurseSettings.Enabled);
	}

	/// <summary>纯规则：客户端且已收到房主值时采用房主值，否则（单机/房主/旧版房主未发）采用本机值。</summary>
	internal static bool ChooseEnemyFireCurse(bool isClient, bool hasHostValue, bool hostValue, bool localValue)
	{
		return isClient && hasHostValue ? hostValue : localValue;
	}

	/// <summary>房主发送：复用本次 act-roll 已发送的 choiceId，追加一条 Index 结果；不占用新的 choiceId。</summary>
	internal static void SendHostSetting(PlayerChoiceSynchronizer synchronizer, Player authorityPlayer, uint choiceId, int actIndex)
	{
		try
		{
			bool enabled = FireCurseSettings.Enabled;
			synchronizer.SyncLocalChoice(authorityPlayer, choiceId, PlayerChoiceResult.FromIndex(enabled ? 1 : 0));
			PackLog.Info(LogTag, $"enemy fire curse host sync sent: act={actIndex} choiceId={choiceId} authority={authorityPlayer.NetId} enabled={enabled}");
		}
		catch (Exception ex)
		{
			PackLog.Warn(LogTag, $"enemy fire curse host sync send failed: act={actIndex} choiceId={choiceId}: {ex.GetType().Name}: {ex.Message}");
		}
	}

	/// <summary>客户端在接收 act-roll 前登记本次期望的房主与 choiceId，并订阅选择事件；事件到达时只认这一条 Index 结果。</summary>
	internal static void BeginReceive(PlayerChoiceSynchronizer synchronizer, Player authorityPlayer, uint choiceId, int actIndex)
	{
		RunState? runState = RunManager.Instance?.DebugOnlyGetState();
		lock (Gate)
		{
			_hasExpected = true;
			_expectedSenderNetId = authorityPlayer.NetId;
			_expectedChoiceId = choiceId;
			if (!ReferenceEquals(_trackedRun, runState))
			{
				_trackedRun = runState;
				_hostEnabled = null;
			}
		}

		EnsureSubscribed(synchronizer);
		PackLog.Info(LogTag, $"enemy fire curse client sync armed: act={actIndex} choiceId={choiceId} authority={authorityPlayer.NetId}");
	}

	private static void EnsureSubscribed(PlayerChoiceSynchronizer synchronizer)
	{
		lock (Gate)
		{
			if (ReferenceEquals(_subscribed, synchronizer))
			{
				return;
			}

			if (_subscribed != null)
			{
				_subscribed.PlayerChoiceReceived -= OnPlayerChoiceReceived;
			}

			_subscribed = synchronizer;
			synchronizer.PlayerChoiceReceived += OnPlayerChoiceReceived;
		}
	}

	private static void OnPlayerChoiceReceived(Player player, uint choiceId, NetPlayerChoiceResult result)
	{
		try
		{
			RunState? runState;
			lock (Gate)
			{
				if (!_hasExpected || player.NetId != _expectedSenderNetId || choiceId != _expectedChoiceId)
				{
					return;
				}

				runState = _trackedRun;
			}

			if (result.type != PlayerChoiceType.Index)
			{
				return;
			}

			RunState? currentRun = RunManager.Instance?.DebugOnlyGetState();
			if (runState != null && !ReferenceEquals(currentRun, runState))
			{
				return;
			}

			RunState? targetRun = runState ?? currentRun;
			if (targetRun == null)
			{
				return;
			}

			PlayerChoiceResult decoded = PlayerChoiceResult.FromNetData(player, targetRun, result);
			if (decoded.ChoiceType != PlayerChoiceType.Index)
			{
				return;
			}

			bool enabled = decoded.AsIndex() != 0;
			lock (Gate)
			{
				_hasExpected = false;
				_trackedRun = targetRun;
				_hostEnabled = enabled;
			}

			FireCurseMap.RefreshLocalMapPointVisuals("enemy-fire-curse-host-sync");
			PackLog.Info(LogTag, $"enemy fire curse host sync received: sender={player.NetId} choiceId={choiceId} enabled={enabled}");
		}
		catch (Exception ex)
		{
			PackLog.Warn(LogTag, $"enemy fire curse host sync receive failed: sender={player.NetId} choiceId={choiceId}: {ex.GetType().Name}: {ex.Message}");
		}
	}
}
