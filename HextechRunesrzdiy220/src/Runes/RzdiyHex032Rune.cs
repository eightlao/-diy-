using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunesrzdiy220;

/// <summary>「淬白」（通用，第一幕出现）：牌组里的基础打击和基础防御升级后从牌组中移除。</summary>
public sealed class RzdiyHex032Rune : PackHexRune
{
	// 第一幕出现；牌组里没有基础打击/防御（淬白无从生效）→ 不出现。
	protected override bool IsSelectable(Player player)
	{
		return player.RunState.CurrentActIndex == 0
			&& player.Deck.Cards.Any(static card => card.IsBasicStrikeOrDefend);
	}

	// 只删“基础打防”（初始的打击/防御）：IsBasicStrikeOrDefend = Rarity.Basic + Strike/Defend tag。
	// 不要用 CardTag.Strike 全量匹配，那会把「适应打击」「完美打击」等非基础牌也删掉。
	private static bool IsBasicStrikeOrDefendInHolderDeck(CardModel card)
	{
		return card.Pile?.Type == PileType.Deck
			&& card.IsBasicStrikeOrDefend
			&& card.Owner.GetRelic<RzdiyHex032Rune>() != null;
	}

	private static async Task RemoveFromDeckAsync(List<CardModel> cards)
	{
		foreach (CardModel card in cards)
		{
			// 移除前一张牌时，其他效果可能已经把这张也移走了。
			if (card.Pile?.Type == PileType.Deck)
			{
				await CardPileCmd.RemoveFromDeck(card);
			}
		}
	}

	/// <summary>移除刚升级的基础打击和基础防御。</summary>
	/// <remarks>
	/// 原版没有“升级后”的 Hook。休息处、事件、奖励、遗物、商店和战斗中的升级都经过这个命令（单张的重载也转调它），各端都会执行；
	/// 但命令本身是同步的，这些调用方之后也没有共同的可等待时机，所以移除交给 <c>TaskHelper.RunSafely</c>，出错时由原版记录。
	/// 移除只在有其他效果响应移牌并播放动画时才需要等待，通常在升级命令返回前就已经完成。
	/// </remarks>
	[HarmonyPatch(typeof(CardCmd), nameof(CardCmd.Upgrade), typeof(IEnumerable<CardModel>), typeof(CardPreviewStyle))]
	[PackPatch("rune.rzdiy-032.remove-upgraded", "淬白", Hexes = [typeof(RzdiyHex032Rune)])]
	private static class RemoveUpgradedPatch
	{
		[HarmonyPrefix]
		private static void Prefix(ref IEnumerable<CardModel> cards, out List<(CardModel Card, int Level)> __state)
		{
			// 传进来的可能是惰性序列，先取出来，避免这里和原版各枚举一次。
			List<CardModel> list = cards.ToList();
			cards = list;
			__state = list
				.Where(IsBasicStrikeOrDefendInHolderDeck)
				.Select(static card => (card, card.CurrentUpgradeLevel))
				.ToList();
		}

		// 已经满级的牌、战斗正在结束时的升级都会被原版跳过，按等级确认真的升级了。
		[HarmonyPostfix]
		private static void Postfix(List<(CardModel Card, int Level)> __state)
		{
			List<CardModel> upgraded = __state
				.Where(static entry => entry.Card.CurrentUpgradeLevel > entry.Level)
				.Select(static entry => entry.Card)
				.ToList();
			if (upgraded.Count > 0)
			{
				TaskHelper.RunSafely(RemoveFromDeckAsync(upgraded));
			}
		}
	}
}
