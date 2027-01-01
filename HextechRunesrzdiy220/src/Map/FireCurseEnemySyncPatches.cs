using System.Reflection;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Game;

namespace HextechRunesrzdiy220;

/// <summary>
/// 房主构造幕掷骰后，把敌方 169 火堆版开关追加到同一条 Index 载荷尾部。
/// 不再用同一 choiceId 发第二条选择结果，避免原版 PlayerChoiceSynchronizer 的缓冲被重复结果破坏。
/// </summary>
[HarmonyPatch]
[PackPatch("shared.fire-curse.act-roll-encode", "火堆诅咒：多人时敌方诅咒项链采用房主开关（写入幕掷骰载荷）", Optional = true)]
internal static class FireCurseActRollEncodePatch
{
	[HarmonyTargetMethod]
	private static MethodBase? Target() => HextechInternals.CreateActRollMethod;

	[HarmonyPostfix]
	private static void Postfix(PlayerChoiceResult __result, int actIndex)
	{
		try
		{
			if (RunManager.Instance?.NetService?.Type != NetGameType.Host)
			{
				return;
			}

			if (FireCurseEnemySync.AppendToActRoll(__result, actIndex, FireCurseSettings.Enabled))
			{
				PackLog.Info("FireCurse", $"enemy fire curse host sync embedded: act={actIndex} enabled={FireCurseSettings.Enabled}");
			}
		}
		catch (Exception ex)
		{
			PackLog.Warn("FireCurse", $"enemy fire curse act-roll encode failed: {ex.GetType().Name}: {ex.Message}");
		}
	}
}

/// <summary>客户端解码幕掷骰载荷时，顺带取出尾部追加的房主开关；旧版载荷没有该段时回退本机值。</summary>
[HarmonyPatch]
[PackPatch("shared.fire-curse.act-roll-decode", "火堆诅咒：多人时敌方诅咒项链采用房主开关（读取幕掷骰载荷）", Optional = true)]
internal static class FireCurseActRollDecodePatch
{
	[HarmonyTargetMethod]
	private static MethodBase? Target() => HextechInternals.TryDecodeActRollMethod;

	[HarmonyPostfix]
	private static void Postfix(PlayerChoiceResult result, int expectedActIndex, bool __result)
	{
		try
		{
			if (!__result || !FireCurseEnemySync.TryReadFromActRoll(result, expectedActIndex, out bool enabled))
			{
				return;
			}

			FireCurseEnemySync.RecordHostSetting(RunManager.Instance?.DebugOnlyGetState(), expectedActIndex, enabled);
			PackLog.Info("FireCurse", $"enemy fire curse host sync received: act={expectedActIndex} enabled={enabled}");
		}
		catch (Exception ex)
		{
			PackLog.Warn("FireCurse", $"enemy fire curse act-roll decode failed: {ex.GetType().Name}: {ex.Message}");
		}
	}
}

/// <summary>
/// 兼容旧房主（0.1.58 及以前）：它们仍用幕掷骰的 choiceId 追加第二条 Index 载荷。
/// 这条消息不是任何等待方要的结果，直接跳过原版 OnReceivePlayerChoice，
/// 保留先到的幕掷骰缓冲项；否则第二次 SetResult 会抛异常并删掉缓冲，客户端再也等不到幕掷骰。
/// </summary>
[HarmonyPatch(typeof(PlayerChoiceSynchronizer), "OnReceivePlayerChoice")]
[PackPatch("shared.fire-curse.legacy-choice-guard", "火堆诅咒：拦截旧版同 choiceId 的开关载荷，保护原版选择缓冲", Optional = true)]
internal static class FireCurseLegacyChoiceGuardPatch
{
	[HarmonyPrefix]
	[HarmonyPriority(Priority.Low)]
	private static bool Prefix(NetPlayerChoiceResult result)
	{
		try
		{
			if (!FireCurseEnemySync.TryConsumeLegacyHostPayload(result, out bool recognized))
			{
				return true;
			}

			PackLog.Info("FireCurse", "enemy fire curse legacy payload consumed before PlayerChoiceSynchronizer buffering");
			return false;
		}
		catch (Exception ex)
		{
			PackLog.Warn("FireCurse", $"enemy fire curse legacy payload guard failed: {ex.GetType().Name}: {ex.Message}");
			return true;
		}
	}
}