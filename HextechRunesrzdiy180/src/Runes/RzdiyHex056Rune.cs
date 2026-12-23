namespace HextechRunesrzdiy180;

/// <summary>你的所有牌打出后都会回到抽牌堆顶</summary>
public sealed partial class RzdiyHex056Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	// 所有己方牌（含原版会进弃牌堆/消耗堆/能力牌离场的牌）的结算去向都改成抽牌堆顶。
	public override (PileType, CardPilePosition) ModifyCardPlayResultPileTypeAndPositionCompat(
		CardModel card, bool isAutoPlay, ResourceInfo resources, PileType pileType, CardPilePosition position)
	{
		if (card.IsCanonical || card.Owner != Owner)
		{
			return (pileType, position);
		}

		return (PileType.Draw, CardPilePosition.Top);
	}
}
