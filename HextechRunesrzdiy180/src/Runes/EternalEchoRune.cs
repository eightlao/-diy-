using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunesrzdiy180;

/// <summary>「永恒回响」（通用，联机）：你获得遗物时，每名存活队友获得同样的遗物。海克斯，以及会改写地图或牌组的先古遗物除外。</summary>
public sealed class EternalEchoRune : PackHexRune, IMultiplayerOnlyHex
{
	// 队友因此获得的遗物不再触发任何人的永恒回响。
	private static readonly HextechScopedDepthGuard Echoing = new();

	private async Task<RelicModel> EchoAfterObtainAsync(Task<RelicModel> original)
	{
		RelicModel obtained = await original;
		try
		{
			if (obtained is null
				|| Echoing.IsActive
				|| Owner.Creature is not { IsDead: false }
				|| !CanEcho(obtained)
				|| AutoPlay.GetOtherAlivePlayers(Owner) is not { Count: > 0 } teammates)
			{
				return obtained!;
			}

			Type relicType = obtained.GetType();
			await Echoing.RunAsync(async () =>
			{
				Flash();
				PackLog.Info("EternalEcho", $"echo start: relic={obtained.Id.Entry} source={Owner.NetId} targets={teammates.Count}.");
				foreach (Player teammate in teammates.Where(static teammate => teammate.Creature is { IsAlive: true }))
				{
					try
					{
						await RelicBundleGrantHelper.GrantRelics(teammate, [relicType]);
					}
					catch (Exception ex)
					{
						// 单个队友失败不能中断后面队友的授予（也避免异常只在一端冒泡→命令流分叉）；如实记日志。
						PackLog.Warn("EternalEcho", $"echo grant failed: relic={obtained.Id.Entry} source={Owner.NetId} target={teammate.NetId} error={ex.GetType().Name}: {ex.Message}");
					}
				}
			});
		}
		catch (Exception ex)
		{
			// 回响是附加效果：任何异常都不能打断“获得遗物”本身的流程（奖励/事件停在半途会黑屏/软锁）。
			PackLog.Warn("EternalEcho", $"echo aborted: relic={obtained?.Id.Entry} source={Owner?.NetId} error={ex.GetType().Name}: {ex.Message}");
		}

		return obtained!;
	}

	// 海克斯重复发放会再走一遍拾取流程；后四件先古遗物会重建地图或改写牌组，也不能重复发放。
	private static bool CanEcho(RelicModel relic)
	{
		return relic is not (HextechRelicBase or ArchaicTooth or TouchOfOrobas or GoldenCompass or DustyTome)
			&& !HextechRunesApi.IsHextechRelic(relic)
			&& relic.GetType().Assembly != typeof(EternalEchoRune).Assembly;
	}

	[HarmonyPatch(typeof(RelicCmd), nameof(RelicCmd.Obtain), typeof(RelicModel), typeof(Player), typeof(int))]
	[PackPatch("rune.eternal-echo.relic-obtain", "永恒回响", Hexes = [typeof(EternalEchoRune)])]
	private static class RelicObtainPatch
	{
		// 先于本体「复视」的后缀包住任务，使队友的遗物总在复视的副本之前发放，
		// 与奖励界面的先后一致；否则直接获得遗物时，各端的遗物次序会取决于补丁的安装次序。
		[HarmonyPostfix]
		[HarmonyPriority(Priority.High)]
		private static void Postfix(Player player, ref Task<RelicModel> __result)
		{
			if (player.Creature is not { IsDead: false } || player.GetRelic<EternalEchoRune>() is not { } rune)
			{
				return;
			}

			try
			{
				__result = rune.EchoAfterObtainAsync(__result);
			}
			catch (Exception ex)
			{
				// 补丁自身异常绝不能影响原版 RelicCmd.Obtain 的返回任务。
				PackLog.Warn("EternalEcho", $"echo postfix skipped: player={player.NetId} error={ex.GetType().Name}: {ex.Message}");
			}
		}
	}
}
