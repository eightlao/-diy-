namespace HextechRunesrzdiy180;

/// <summary>随机删除10张未升级的牌</summary>
public sealed partial class RzdiyHex099Rune : RzdiyHexBatchRune
{
	public override bool HasUponPickupEffect => true;

	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task AfterObtained()
	{
		List<CardModel> candidates = Owner.Deck.Cards
			.Where(static card => card.IsRemovable && card.CurrentUpgradeLevel == 0)
			.ToList();
		if (candidates.Count == 0)
		{
			return;
		}

		List<CardModel> selected = HextechStableRandom.PickDistinct(
			candidates,
			Math.Min(10, candidates.Count),
			(RunState)Owner.RunState,
			HextechStableRandom.CardKey,
			"rdiy-099-scrap",
			HextechStableRandom.PlayerKey(Owner));
		if (selected.Count == 0)
		{
			return;
		}

		Flash();
		await CardPileCmd.RemoveFromDeck(selected, showPreview: false);
	}
}
