namespace HextechRunesrzdiy180;

/// <summary>「次品淘汰」（通用）：拾起时，随机移除 10 张未升级的牌。</summary>
public sealed class RzdiyHex099Rune : PackHexRune
{
	private const int RemoveCount = 10;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		List<CardModel> removed = HextechStableRandom.PickDistinct(
			Owner.Deck.Cards.Where(static card => card.IsRemovable && !card.IsUpgraded),
			RemoveCount,
			(RunState)Owner.RunState,
			HextechStableRandom.CardKey,
			"rdiy-099-scrap",
			HextechStableRandom.PlayerKey(Owner));
		if (removed.Count > 0)
		{
			Flash();
			await CardPileCmd.RemoveFromDeck(removed, showPreview: false);
		}
	}
}
