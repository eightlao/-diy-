using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunesrzdiy180;

/// <summary>你的打击和防御升级后从卡组中移除</summary>
public sealed partial class RzdiyHex032Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => player.RunState.CurrentActIndex == 0;

	// 原版没有“升级后”模型 Hook：CardCmd.Upgrade 是休息处锻造/事件/卡牌等升级路径的统一入口。
	// 挂在批量重载上（单张重载会转调它），对“刚升级且仍在牌组里”的打击/防御执行移除。
	[HarmonyPatch(typeof(CardCmd), nameof(CardCmd.Upgrade), typeof(IEnumerable<CardModel>), typeof(CardPreviewStyle))]
	private static class UpgradedStrikeOrDefendRemovalPatch
	{
		[HarmonyPrefix]
		private static void Prefix(IEnumerable<CardModel> cards, out List<CardModel>? __state)
		{
			__state = null;
			try
			{
				__state = cards.ToList();
			}
			catch (Exception)
			{
			}
		}

		[HarmonyPostfix]
		private static void Postfix(List<CardModel>? __state)
		{
			if (__state == null || __state.Count == 0)
			{
				return;
			}

			List<CardModel> toRemove = new();
			foreach (CardModel card in __state)
			{
				try
				{
					if (card.Pile?.Type != PileType.Deck)
					{
						continue;
					}
					Player? owner = card.Owner;
					if (owner == null || owner.GetRelic<RzdiyHex032Rune>() == null)
					{
						continue;
					}
					if (!card.Tags.Contains(CardTag.Strike) && !card.Tags.Contains(CardTag.Defend))
					{
						continue;
					}
					toRemove.Add(card);
				}
				catch (Exception)
				{
				}
			}

			if (toRemove.Count > 0)
			{
				TaskHelper.RunSafely(RemoveFromDeckAsync(toRemove));
			}
		}

		private static async Task RemoveFromDeckAsync(List<CardModel> cards)
		{
			try
			{
				List<CardModel> remaining = cards.Where(card => card.Pile?.Type == PileType.Deck).ToList();
				if (remaining.Count > 0)
				{
					await CardPileCmd.RemoveFromDeck(remaining, showPreview: true);
				}
			}
			catch (Exception)
			{
			}
		}
	}
}
