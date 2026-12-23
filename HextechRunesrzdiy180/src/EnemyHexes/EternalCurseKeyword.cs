using MegaCrit.Sts2.Core.Hooks;

namespace HextechRunesrzdiy180;

internal static class RzdiyHexEternalKeyword
{
	internal static void TryApply(IRunState runState)
	{
		bool hex125 = PackEnemyHexState.IsActive(runState, typeof(RzdiyHex125EnemyRune));
		bool hex126 = PackEnemyHexState.IsActive(runState, typeof(RzdiyHex126EnemyRune));
		if (!hex125 && !hex126)
		{
			return;
		}

		foreach (Player player in runState.Players)
		{
			if (player.Creature.IsDead)
			{
				continue;
			}

			foreach (CardModel card in player.Deck.Cards)
			{
				if (card.Type == CardType.Curse && !card.Keywords.Contains(CardKeyword.Eternal))
				{
					card.AddKeyword(CardKeyword.Eternal);
				}
			}
		}
	}
}

// ============================================================================
// 120 的「获得」部分与 125/126 的诅咒永恒共用的房间入口钩子。
// 036 已改为 SetMonsterHexesForAct postfix 的「拿到就触发」，不再挂在这里（避免重启房间重复赛牌）。
// ============================================================================

[HarmonyPatch(typeof(Hook), nameof(Hook.AfterRoomEntered), typeof(IRunState), typeof(AbstractRoom))]
internal static class RzdiyEnemy13RoomEnteredHook
{
	[HarmonyPostfix]
	private static void Postfix(IRunState runState, AbstractRoom room)
	{
		try { RzdiyHexEternalKeyword.TryApply(runState); }
		catch (Exception ex) { PackLog.Warn("RzdiyEnemy13", $"125/126 eternal apply failed: {ex.GetType().Name}: {ex.Message}"); }
	}
}

[HarmonyPatch(typeof(Hook), nameof(Hook.AfterRewardTaken), typeof(IRunState), typeof(Player), typeof(Reward))]
internal static class RzdiyEnemy13RewardTakenHook
{
	[HarmonyPostfix]
	private static void Postfix(IRunState runState, Player player, Reward reward)
	{
		try { RzdiyHexEternalKeyword.TryApply(runState); }
		catch (Exception ex) { PackLog.Warn("RzdiyEnemy13", $"125/126 eternal apply failed: {ex.GetType().Name}: {ex.Message}"); }
	}
}
