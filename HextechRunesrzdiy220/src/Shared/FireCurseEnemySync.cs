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

	/// <summary>专用 Index 载荷：不能与海斗 act-roll 的 Index 载荷（Magic=0x48585452）混淆。</summary>
	internal const int EnemySyncMagic = 0x525A3232;
	internal const int EnemySyncVersion = 1;

	private static readonly object Gate = new();
	private static PlayerChoiceSynchronizer? _subscribed;
	private static bool _hasExpected;
	private static ulong _expectedSenderNetId;
	private static uint _expectedChoiceId;
	private static int _expectedActIndex;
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

	/// <summary>校验一条 Index 载荷是否为本模组的火堆开关同步（[专用标记, 版本, 幕号, 0/1]），不把 act-roll 载荷误认成开关。</summary>
	internal static bool IsEnemyFireCursePayload(IReadOnlyList<int>? indexes, int expectedActIndex, out bool enabled)
	{
		enabled = false;
		if (indexes is not { Count: 4 }
			|| indexes[0] != EnemySyncMagic
			|| indexes[1] != EnemySyncVersion
			|| indexes[2] != expectedActIndex
			|| (indexes[3] != 0 && indexes[3] != 1))
		{
			return false;
		}

		enabled = indexes[3] != 0;
		return true;
	}

	/// <summary>房主发送：复用本次 act-roll 已发送的 choiceId，追加一条带专用标记的 Index 载荷；不占用新的 choiceId。</summary>
	internal static void SendHostSetting(PlayerChoiceSynchronizer synchronizer, Player authorityPlayer, uint choiceId, int actIndex)
	{
		try
		{
			bool enabled = FireCurseSettings.Enabled;
			synchronizer.SyncLocalChoice(authorityPlayer, choiceId, PlayerChoiceResult.FromIndexes([EnemySyncMagic, EnemySyncVersion, actIndex, enabled ? 1 : 0]));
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
			_expectedActIndex = actIndex;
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
			int expectedActIndex;
			lock (Gate)
			{
				if (!_hasExpected || player.NetId != _expectedSenderNetId || choiceId != _expectedChoiceId)
				{
					return;
				}

				runState = _trackedRun;
				expectedActIndex = _expectedActIndex;
			}

			// 海斗 act-roll 本身也是 Index 载荷；必须按专用标记/版本/幕号识别，绝不能把 act-roll 当成开关。
			if (result.type != PlayerChoiceType.Index || !IsEnemyFireCursePayload(result.indexes, expectedActIndex, out bool enabled))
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

			lock (Gate)
			{
				_hasExpected = false;
				_trackedRun = targetRun;
				_hostEnabled = enabled;
			}

			FireCurseMap.RefreshLocalMapPointVisuals("enemy-fire-curse-host-sync");
			PackLog.Info(LogTag, $"enemy fire curse host sync received: sender={player.NetId} choiceId={choiceId} act={expectedActIndex} enabled={enabled}");
		}
		catch (Exception ex)
		{
			PackLog.Warn(LogTag, $"enemy fire curse host sync receive failed: sender={player.NetId} choiceId={choiceId}: {ex.GetType().Name}: {ex.Message}");
		}
	}
}
