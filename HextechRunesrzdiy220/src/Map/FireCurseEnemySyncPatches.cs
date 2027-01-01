using MegaCrit.Sts2.Core.Multiplayer.Game;

namespace HextechRunesrzdiy220;

/// <summary>房主幕掷骰发送完成后，复用本次 act-roll 的 choiceId 追加一条 Index 结果，告知客户端敌方 169 火堆版开关。</summary>
[HarmonyPatch]
[PackPatch("shared.fire-curse.enemy-sync-send", "火堆诅咒：多人时敌方诅咒项链采用房主开关（发送）", Optional = true)]
internal static class FireCurseEnemySyncSendPatch
{
	[HarmonyTargetMethod]
	private static MethodBase? Target() => HextechInternals.SendHostActRoll;

	[HarmonyPostfix]
	private static void Postfix(object[] __args)
	{
		try
		{
			if (RunManager.Instance?.NetService?.Type != NetGameType.Host || __args.Length < 6)
			{
				return;
			}

			int actIndex = (int)__args[1];
			if (__args[3] is not PlayerChoiceSynchronizer synchronizer || __args[4] is not Player authorityPlayer)
			{
				return;
			}

			FireCurseEnemySync.SendHostSetting(synchronizer, authorityPlayer, (uint)__args[5], actIndex);
		}
		catch (Exception ex)
		{
			PackLog.Warn("FireCurse", $"enemy fire curse host sync patch failed: {ex.GetType().Name}: {ex.Message}");
		}
	}
}

/// <summary>客户端在等待房主 act-roll 前登记本次 choiceId 并订阅选择事件，接收同 choiceId 的 Index 结果。</summary>
[HarmonyPatch]
[PackPatch("shared.fire-curse.enemy-sync-receive", "火堆诅咒：多人时敌方诅咒项链采用房主开关（接收）", Optional = true)]
internal static class FireCurseEnemySyncReceivePatch
{
	[HarmonyTargetMethod]
	private static MethodBase? Target() => HextechInternals.ReceiveHostActRoll;

	[HarmonyPrefix]
	private static void Prefix(object[] __args)
	{
		try
		{
			if (RunManager.Instance?.NetService?.Type != NetGameType.Client || __args.Length < 7)
			{
				return;
			}

			// ReceiveHostActRoll(StageSelectionSession session, HextechMayhemModifier modifier, int actIndex, LocalActRoll local, PlayerChoiceSynchronizer synchronizer, Player authorityPlayer, uint choiceId)
			int actIndex = (int)__args[2];
			if (__args[4] is not PlayerChoiceSynchronizer synchronizer || __args[5] is not Player authorityPlayer)
			{
				return;
			}

			FireCurseEnemySync.BeginReceive(synchronizer, authorityPlayer, (uint)__args[6], actIndex);
		}
		catch (Exception ex)
		{
			PackLog.Warn("FireCurse", $"enemy fire curse client sync patch failed: {ex.GetType().Name}: {ex.Message}");
		}
	}
}
