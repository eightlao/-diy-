using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunesrzdiy220;

/// <summary>宝藏发掘、瓦库的收藏、巨型产业与古玩店从“所有遗物/先古遗物”里抽取时，部分先古遗物要先按玩家初始化或确认牌库前提才能发放。</summary>
internal static class AncientRelicSetup
{
	/// <summary>纯可发放判定：当前只对依赖牌库的树叶药膏有额外前提（至少一张可变化的基础打击/防御）。</summary>
	/// <returns>该遗物对这名玩家是否可用。</returns>
	internal static bool IsAvailableForGrant(RelicModel candidate, Player player)
	{
		return candidate is not LeafyPoultice || LeafyPoulticeCompat.HasTransformableTarget(player);
	}

	internal static bool IsAvailableForGrant(RelicModel candidate, bool hasLeafyPoulticeTarget)
	{
		return candidate is not LeafyPoultice || hasLeafyPoulticeTarget;
	}

	internal static bool TryPrepare(RelicModel candidate, Player player, RunState runState)
	{
		if (!IsAvailableForGrant(candidate, player))
		{
			return false;
		}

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
