using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunesrzdiy180;

/// <summary>
/// 永恒回响（通用，棱彩，仅联机）：每当你获得遗物时，每名存活队友获得同名遗物。
/// RelicCmd.Obtain 没有可挂的模型 Hook，仿 MoreTheMerrierRune 用带 HextechPatch 元数据的 Harmony Postfix 包住返回任务。
/// 与复视的复制口径一致：排除本模组海克斯遗物/符文/锻造器，以及会重开地图或改写牌组流程的先古遗物。
/// </summary>
public sealed class EternalEchoRune : HextechRelicBase
{
	private static readonly HextechScopedDepthGuard EchoGuard = new();

	public override bool IsAvailableForPlayer(Player player)
	{
		return IsNetworkMultiplayer();
	}

	internal static bool ShouldEcho(RelicModel relic)
	{
		if (relic is HextechRelicBase
			|| HextechRunesApi.IsHextechRelic(relic)
			|| relic.GetType().Assembly.GetName().Name?.StartsWith("HextechRunesrzdiy180", StringComparison.Ordinal) == true)
		{
			return false;
		}

		return relic is not ArchaicTooth
			and not TouchOfOrobas
			and not GoldenCompass
			and not DustyTome;
	}

	internal static async Task<RelicModel> EchoAfterObtainAsync(Task<RelicModel> original, Player receiver)
	{
		RelicModel obtained = await original;

		if (EchoGuard.IsActive
			|| receiver.Creature.IsDead
			|| receiver.GetRelic<EternalEchoRune>() is not { } rune
			|| rune.Owner != receiver
			|| !ShouldEcho(obtained))
		{
			return obtained;
		}

		List<Player> teammates = GetAliveTeammates(receiver);
		if (teammates.Count == 0)
		{
			return obtained;
		}

		Type relicType = obtained.GetType();
		PackLog.Info("RzdiyEternalEcho", $"echo start: relic={obtained.Id.Entry} source={receiver.NetId} targets={teammates.Count}.");
		await EchoGuard.RunAsync(async () =>
		{
			rune.Flash();
			foreach (Player teammate in teammates)
			{
				if (teammate.Creature == null || teammate.Creature.IsDead)
				{
					continue;
				}

				try
				{
					await RelicBundleGrantHelper.GrantRelics(teammate, [relicType]);
				}
				catch (Exception ex)
				{
					// 单目标失败不能中断后面队友的授予（也避免异常只在一端冒泡→命令流分叉）；
					// 如实记日志，便于从玩家日志定位是否出现两端不一致。
					PackLog.Warn("RzdiyEternalEcho", $"echo grant failed: relic={obtained.Id.Entry} source={receiver.NetId} target={teammate.NetId} error={ex.GetType().Name}: {ex.Message}");
				}
			}
		});

		return obtained;
	}

	internal static List<Player> GetAliveTeammates(Player owner)
	{
		return owner.RunState.Players
			.Where(static player => player.Creature != null && !player.Creature.IsDead)
			.Where(player => player != owner)
			.OrderBy(static player => player.NetId)
			.ToList();
	}

	[HarmonyPatch(typeof(RelicCmd), nameof(RelicCmd.Obtain), typeof(RelicModel), typeof(Player), typeof(int))]
	[PackPatch("rune.eternal-echo.relic-obtain", "永恒回响", Hexes = [typeof(EternalEchoRune)])]
	private static class RelicObtainPatch
	{
		// 显式排序：Higher priority runs earlier（Harmony 约定）。复视的 reward.relic-obtain postfix
		// 与芝士/多多益善同为 400；本 postfix 用 High 先包住原 Task，使直接 RelicCmd.Obtain 的嵌套顺序
		// 与“奖励屏 OnSelect → Echo → AfterRewardTaken”路径一致（复视副本在 Echo 之后才产生），避免
		// 各端因默认同优先级执行序不确定而在遗物顺序/取整上分歧。
		[HarmonyPostfix]
		[HarmonyPriority(Priority.High)]
		private static void Postfix(Player player, ref Task<RelicModel> __result)
		{
			if (player.Creature == null || player.Creature.IsDead || player.GetRelic<EternalEchoRune>() == null)
			{
				return;
			}

			__result = EchoAfterObtainAsync(__result, player);
		}
	}
}
