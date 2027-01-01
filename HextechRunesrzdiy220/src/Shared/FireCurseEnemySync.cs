using MegaCrit.Sts2.Core.Entities.Models;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.Multiplayer.Game;

namespace HextechRunesrzdiy220;

/// <summary>
/// 多人时敌方「诅咒项链」（169）火堆版开关以房主为准：
/// 房主把开关写进幕掷骰（ActRoll）的 Index 载荷尾部；客户端解码同一载荷时取出。
/// 不新增 choiceId，也不再用同一个 choiceId 追加第二条选择结果——
/// 原版 PlayerChoiceSynchronizer 每个 choiceId 只允许一条结果；同 ID 重发会覆盖/丢掉先到的幕掷骰，
/// 让还没开始等待的客户端永远等不到 ActRoll，表现为「某个队友没有海克斯，重进后才有」。
/// 载荷尾部追加字段由旧版解码器忽略（cap 快照只读已知字段），旧客户端回退本机开关；
/// 旧房主（0.1.58 及以前）仍会发同 ID 的第二条 Index 载荷，客户端用专用前缀拦截，避免破坏原版缓冲。
/// 我方 117 与图例/字迹仍按各端本机开关；这里只服务敌方 169 的隐藏规则与描述。
/// </summary>
internal static class FireCurseEnemySync
{
	private const string LogTag = "FireCurse";

	/// <summary>专用标记：旧版独立载荷与幕掷骰尾部追加共用；不能与海斗 act-roll 的 Magic=0x48585452 混淆。</summary>
	internal const int EnemySyncMagic = 0x525A3232;
	internal const int EnemySyncVersion = 1;
	private const int PayloadLength = 4;

	private static readonly object Gate = new();
	private static RunState? _trackedRun;
	private static bool? _hostEnabled;
	private static int _hostEnabledActIndex = -1;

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

	/// <summary>校验一条独立的 Index 载荷是否为旧版火堆开关（[专用标记, 版本, 幕号, 0/1]），不把 act-roll 载荷误认成开关。</summary>
	internal static bool IsEnemyFireCursePayload(IReadOnlyList<int>? indexes, int expectedActIndex, out bool enabled)
	{
		return TryParsePayload(indexes, out int actIndex, out enabled) && actIndex == expectedActIndex;
	}

	/// <summary>解析 4 个整数的火堆开关载荷（独立旧载荷，或新 ActRoll 的尾部追加段）。</summary>
	internal static bool TryParsePayload(IReadOnlyList<int>? indexes, out int actIndex, out bool enabled)
	{
		actIndex = -1;
		enabled = false;
		if (indexes is not { Count: PayloadLength }
			|| indexes[0] != EnemySyncMagic
			|| indexes[1] != EnemySyncVersion
			|| indexes[3] is not (0 or 1))
		{
			return false;
		}

		actIndex = indexes[2];
		enabled = indexes[3] != 0;
		return true;
	}

	/// <summary>把开关追加到幕掷骰 Index 载荷尾部（[标记, 版本, 幕号, 0/1]），随同一条 PlayerChoiceMessage 发送。</summary>
	internal static bool AppendToActRoll(PlayerChoiceResult? result, int actIndex, bool enabled)
	{
		if (result == null)
		{
			return false;
		}

		try
		{
			List<int> payload = result.AsIndexes();
			if (payload.Count >= PayloadLength
				&& payload[payload.Count - PayloadLength] == EnemySyncMagic
				&& payload[payload.Count - PayloadLength + 1] == EnemySyncVersion)
			{
				return false;
			}

			payload.Add(EnemySyncMagic);
			payload.Add(EnemySyncVersion);
			payload.Add(actIndex);
			payload.Add(enabled ? 1 : 0);
			return true;
		}
		catch (InvalidOperationException)
		{
			return false;
		}
	}

	/// <summary>从幕掷骰 Index 载荷尾部读取开关；旧版载荷没有这段时返回 false。</summary>
	internal static bool TryReadFromActRoll(PlayerChoiceResult? result, int expectedActIndex, out bool enabled)
	{
		enabled = false;
		if (result == null)
		{
			return false;
		}

		try
		{
			return TryReadFromActRollPayload(result.AsIndexes(), expectedActIndex, out enabled);
		}
		catch (InvalidOperationException)
		{
			return false;
		}
	}

	/// <summary>纯解析：幕掷骰载荷末尾固定 4 个整数（由房主追加，旧版没有）。</summary>
	internal static bool TryReadFromActRollPayload(IReadOnlyList<int>? payload, int expectedActIndex, out bool enabled)
	{
		enabled = false;
		if (payload is not { Count: >= PayloadLength })
		{
			return false;
		}

		int start = payload.Count - PayloadLength;
		if (payload[start] != EnemySyncMagic
			|| payload[start + 1] != EnemySyncVersion
			|| payload[start + 2] != expectedActIndex
			|| payload[start + 3] is not (0 or 1))
		{
			return false;
		}

		enabled = payload[start + 3] != 0;
		return true;
	}

	/// <summary>记录当前局收到的房主开关；换局时清空旧值。</summary>
	internal static void RecordHostSetting(RunState? runState, int actIndex, bool enabled)
	{
		lock (Gate)
		{
			if (runState != null && !ReferenceEquals(_trackedRun, runState))
			{
				_trackedRun = runState;
				_hostEnabled = null;
			}

			if (runState == null)
			{
				return;
			}

			_hostEnabled = enabled;
			_hostEnabledActIndex = actIndex;
		}
	}

	/// <summary>
	/// 兼容旧房主（0.1.58 及以前）：它们仍会用幕掷骰的 choiceId 再发一条 [标记, 版本, 幕号, 0/1] 独立载荷。
	/// 这条消息不是任何等待方要的“第一个同 ID 结果”，必须跳过原版 OnReceivePlayerChoice，
	/// 否则会用已完成的缓冲项再次 SetResult 抛异常并删掉先到的幕掷骰，造成客户端空等。
	/// </summary>
	internal static bool TryConsumeLegacyHostPayload(NetPlayerChoiceResult result, out bool recognized)
	{
		recognized = false;
		if (result.type != PlayerChoiceType.Index
			|| !TryParsePayload(result.indexes, out int actIndex, out bool enabled))
		{
			return false;
		}

		recognized = true;
		RunState? runState = RunManager.Instance?.DebugOnlyGetState();
		RecordHostSetting(runState, actIndex, enabled);
		PackLog.Info(LogTag, $"enemy fire curse host sync received (legacy payload): act={actIndex} enabled={enabled}");
		return true;
	}

	/// <summary>调试/测试辅助：当前缓存的房主开关（无值或已换局时为 null）。</summary>
	internal static bool? CachedHostSetting(RunState? runState)
	{
		lock (Gate)
		{
			return runState != null && ReferenceEquals(_trackedRun, runState) ? _hostEnabled : null;
		}
	}

	internal static int CachedHostSettingActIndex(RunState? runState)
	{
		lock (Gate)
		{
			return runState != null && ReferenceEquals(_trackedRun, runState) ? _hostEnabledActIndex : -1;
		}
	}
}