namespace HextechRunesrzdiy180;

/// <summary>你每丢弃一张牌，丢弃牌堆顶的一张牌，以此法丢弃的奇巧牌会打出</summary>
public sealed partial class RzdiyHex134Rune : RzdiyHexBatchRune
{
	private bool _discardingTopCard;

	protected override bool IsRoleAllowed(Player player) => IsSilentPlayer(player);

	public override async Task AfterCardDiscarded(PlayerChoiceContext choiceContext, CardModel card)
	{
		if (_discardingTopCard
			|| card.Owner != Owner
			|| Owner.Creature.IsDead
			|| CombatManager.Instance.IsOverOrEnding
			|| Owner.Creature.CombatState == null)
		{
			return;
		}

		// 本效果自身造成的弃牌不再反向触发本符文，避免无限连锁；其余所有弃牌都各触发一次。
		_discardingTopCard = true;
		try
		{
			await CardPileCmd.ShuffleIfNecessary(choiceContext, Owner);
			CardModel? topCard = PileType.Draw.GetPile(Owner).Cards.FirstOrDefault();
			if (topCard == null)
			{
				return;
			}

			Flash();
			await CardCmd.Discard(choiceContext, topCard);
			// 新版：以此法丢弃的奇巧牌会打出。官方 Sly 的自动打出只收集“从手牌弃掉”的牌，
			// 从抽牌堆顶弃掉的牌不在其 slyCards 列表里，所以这里显式补一次 SlyDiscard 自动打出。
			if (topCard.IsSlyThisTurn && topCard.Pile?.Type == PileType.Discard)
			{
				await CardCmd.AutoPlay(choiceContext, topCard, null, AutoPlayType.SlyDiscard);
			}
		}
		finally
		{
			_discardingTopCard = false;
		}
	}
}
