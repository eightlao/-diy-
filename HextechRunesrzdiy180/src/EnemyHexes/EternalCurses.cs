using MegaCrit.Sts2.Core.Hooks;

namespace HextechRunesrzdiy180;

/// <summary>敌方「痛苦永存」与「黑蜡烛」共用：玩家牌组中的诅咒获得永恒。</summary>
/// <remarks>关键词不随卡牌存档，因此每次进入房间和领取奖励后补一次；已有永恒的牌不受影响，可以重复执行。</remarks>
internal static class EternalCurses
{
	private static void Apply(IRunState runState)
	{
		if (!EnemyHexState.IsActive<RzdiyHex125EnemyRune>(runState) && !EnemyHexState.IsActive<RzdiyHex126EnemyRune>(runState))
		{
			return;
		}

		foreach (CardModel card in runState.Players
			.Where(static player => !player.Creature.IsDead)
			.SelectMany(static player => player.Deck.Cards)
			.Where(static card => card.Type == CardType.Curse && !card.Keywords.Contains(CardKeyword.Eternal)))
		{
			card.AddKeyword(CardKeyword.Eternal);
		}
	}

	[HarmonyPatch(typeof(Hook), nameof(Hook.AfterRoomEntered), typeof(IRunState), typeof(AbstractRoom))]
	[PackPatch("enemy-hex.eternal-curses.room", "敌方海克斯：痛苦永存、黑蜡烛")]
	private static class RoomEnteredPatch
	{
		[HarmonyPostfix]
		private static void Postfix(IRunState runState) => Apply(runState);
	}

	[HarmonyPatch(typeof(Hook), nameof(Hook.AfterRewardTaken), typeof(IRunState), typeof(Player), typeof(Reward))]
	[PackPatch("enemy-hex.eternal-curses.reward", "敌方海克斯：痛苦永存、黑蜡烛")]
	private static class RewardTakenPatch
	{
		[HarmonyPostfix]
		private static void Postfix(IRunState runState) => Apply(runState);
	}
}
