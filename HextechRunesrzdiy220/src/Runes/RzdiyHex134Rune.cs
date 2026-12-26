namespace HextechRunesrzdiy220;

/// <summary>「极速翻滚」（猎人）：你每丢弃一张牌，就丢弃抽牌堆顶的一张牌；以此法丢弃的奇巧牌会打出。</summary>
public sealed class RzdiyHex134Rune : PackHexRune
{
	// 处理期间的弃牌（包括奇巧牌打出后引起的）不再触发，否则会一直丢完抽牌堆。
	private bool _isResolving;

	public override async Task AfterCardDiscarded(PlayerChoiceContext choiceContext, CardModel card)
	{
		if (_isResolving
			|| card.Owner != Owner
			|| Owner.Creature.IsDead
			|| CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}

		_isResolving = true;
		try
		{
			await CardPileCmd.ShuffleIfNecessary(choiceContext, Owner);
			if (PileType.Draw.GetPile(Owner).Cards.FirstOrDefault() is not { } topCard)
			{
				return;
			}

			Flash();
			await CardCmd.Discard(choiceContext, topCard);

			// 原版只自动打出从手牌丢弃的奇巧牌，从抽牌堆丢弃的要在这里打出。
			if (topCard.IsSlyThisTurn && topCard.Pile?.Type == PileType.Discard)
			{
				await CardCmd.AutoPlay(choiceContext, topCard, null, AutoPlayType.SlyDiscard);
			}
		}
		finally
		{
			_isResolving = false;
		}
	}
}
