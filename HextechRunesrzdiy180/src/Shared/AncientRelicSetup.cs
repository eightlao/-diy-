using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunesrzdiy180;

/// <summary>宝藏发掘与古玩店从“所有遗物”里抽取时，部分先古遗物要先按玩家初始化才能发放。</summary>
internal static class AncientRelicSetup
{
	/// <returns>该遗物对这名玩家是否可用。</returns>
	internal static bool TryPrepare(RelicModel candidate, Player player, RunState runState)
	{
		return candidate switch
		{
			ArchaicTooth tooth => tooth.SetupForPlayer(player),
			TouchOfOrobas touch => touch.SetupForPlayer(player),
			DustyTome tome => tome.AncientCard != null || TrySetupDustyTome(tome, player, runState),
			_ => true
		};
	}

	// 原版的 DustyTome.SetupForPlayer 会消耗玩家的奖励随机数。这里只是构建候选池，不能影响之后的奖励，改用稳定随机选牌。
	private static bool TrySetupDustyTome(DustyTome tome, Player player, RunState runState)
	{
		List<CardModel> cards = player.Character.CardPool
			.GetUnlockedCards(player.UnlockState, player.RunState.CardMultiplayerConstraint)
			.Where(static card => card.Rarity == CardRarity.Ancient
				&& ArchaicTooth.TranscendenceCards.All(transcendence => transcendence.Id != card.Id))
			.ToList();
		if (cards.Count == 0)
		{
			return false;
		}

		tome.AncientCard = cards[HextechStableRandom.Index(
			runState,
			cards.Count,
			"rdiy-dusty-tome",
			HextechStableRandom.PlayerKey(player),
			runState.CurrentActIndex.ToString())].Id;
		return true;
	}
}
