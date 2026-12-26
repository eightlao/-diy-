namespace HextechRunesrzdiy220;

/// <summary>「西西弗斯」（通用）：打出的所有牌（包括能力牌和会消耗的牌）结算后都放到抽牌堆顶。</summary>
public sealed class RzdiyHex056Rune : PackHexRune
{
	public override (PileType, CardPilePosition) ModifyCardPlayResultPileTypeAndPositionCompat(
		CardModel card, bool isAutoPlay, ResourceInfo resources, PileType pileType, CardPilePosition position)
	{
		return card.IsMutable && card.Owner == Owner ? (PileType.Draw, CardPilePosition.Top) : (pileType, position);
	}
}
