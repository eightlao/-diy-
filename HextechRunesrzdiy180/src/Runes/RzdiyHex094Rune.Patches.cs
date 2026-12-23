using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunesrzdiy180;

/// <summary>
/// 天鹅绒颈圈（VelvetChoker）没有可写 SavedProperty：DisplayAmount 和 ShouldPreventCardPlay 都实时读
/// GetCardsPlayedThisTurn()（战斗历史计数），所以 094 的 int 反射完全碰不到它。
/// 给这个“读计数器”加 094 的 +2，并封顶在它自己的 DynamicVars.Cards 阈值（6）：
/// 起手即计 2 张 → 整回合最多再打 4 张；不会显示/计算成 7、8 的溢出值。
/// </summary>
[HarmonyPatch(typeof(VelvetChoker), "GetCardsPlayedThisTurn")]
[PackPatch("rzdiy-hex094.velvet-choker-counter", "尖端发明家-天鹅绒颈圈计数", Hexes = [typeof(RzdiyHex094Rune)])]
internal static class RzdiyHex094VelvetChokerCounterPatch
{
	[HarmonyPostfix]
	private static void Postfix(VelvetChoker __instance, ref int __result)
	{
		if (!CombatManager.Instance.IsInProgress || __instance.Owner?.GetRelic<RzdiyHex094Rune>() == null)
		{
			return;
		}
		__result = Math.Min(__instance.DynamicVars.Cards.IntValue, __result + 2);
	}
}

/// <summary>
/// round136：LetterOpener 的 AfterSideTurnStart 在 094 的 AfterPlayerTurnStart 之后才把 SkillsPlayedThisTurn 清零，
/// 原先 094 的 +2 会在 Turn>=2 被立即吃掉。这里在清零后补回 +2（Turn 1 原文不清零，仍由 AfterPlayerTurnStart 处理）。
/// </summary>
[HarmonyPatch(typeof(LetterOpener), nameof(LetterOpener.AfterSideTurnStart))]
[PackPatch("rzdiy-hex094.letter-opener-late-bump", "尖端发明家-开信刀轮末重置后补计数", Hexes = [typeof(RzdiyHex094Rune)])]
internal static class RzdiyHex094LetterOpenerLateBumpPatch
{
	private static int _logged;

	[HarmonyPostfix]
	private static void Postfix(LetterOpener __instance, CombatSide side, IReadOnlyList<Creature> participants)
	{
		try
		{
			if (side != CombatSide.Player
				|| __instance.Owner?.Creature == null
				|| __instance.Owner.Creature.IsDead
				|| !participants.Contains(__instance.Owner.Creature)
				|| __instance.Owner.GetRelic<RzdiyHex094Rune>() == null
				|| __instance.Owner.PlayerCombatState.TurnNumber == 1)
			{
				return;
			}

			int changed = RzdiyHex094Rune.BumpCounterState(__instance, 2);
			if (changed > 0)
			{
				int n = System.Threading.Interlocked.Increment(ref _logged);
				if (n <= 5) PackLog.Info("Rzdiy094", $"LetterOpener +2 applied after its turn reset (count={n}, display={__instance.DisplayAmount}).");
			}
		}
		catch (Exception ex)
		{
			PackLog.Warn("Rzdiy094", $"LetterOpener late bump failed: {ex.GetType().Name}: {ex.Message}");
		}
	}
}
