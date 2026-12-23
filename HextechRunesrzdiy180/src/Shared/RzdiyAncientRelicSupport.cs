using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunesrzdiy180;

/// <summary>062/063 的“所有遗物”候选池前置：先古遗物里 ArchaicTooth / TouchOfOrobas / DustyTome 需要玩家相关前置。</summary>
internal static class RzdiyAncientRelicSupport
{
	internal static bool Prepare(RelicModel candidate, Player player, RunState runState)
	{
		switch (candidate)
		{
			case ArchaicTooth tooth:
				return tooth.SetupForPlayer(player);
			case TouchOfOrobas touch:
				return touch.SetupForPlayer(player);
			case DustyTome tome:
				if (tome.AncientCard == null)
				{
					PrepareDustyTome(tome, player, runState);
				}

				return tome.AncientCard != null;
			default:
				return true;
		}
	}

	// DustyTome.SetupForPlayer 用 PlayerRng.Rewards 随机抽牌，会推进共享随机；这里改用稳定随机预先设定它的先古牌。
	private static void PrepareDustyTome(DustyTome tome, Player player, RunState runState)
	{
		List<CardModel> cards = player.Character.CardPool
			.GetUnlockedCards(player.UnlockState, player.RunState.CardMultiplayerConstraint)
			.Where(static card => card.Rarity == CardRarity.Ancient)
			.Where(static card => ArchaicTooth.TranscendenceCards.All(transcendence => transcendence.Id != card.Id))
			.ToList();
		if (cards.Count == 0)
		{
			return;
		}

		int index = HextechStableRandom.Index(
			runState,
			cards.Count,
			"rdiy-dusty-tome",
			HextechStableRandom.PlayerKey(player),
			runState.CurrentActIndex.ToString());
		tome.AncientCard = cards[index].Id;
	}
}
