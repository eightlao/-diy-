namespace HextechRunesrzdiy180;

internal static class HextechCombatHistoryHelper
{
	public static int CountOwnedCardsPlayed(Player? owner, Func<CardModel, bool> matches)
	{
		if (owner == null) return 0;
		ulong ownerId = owner.NetId;
		return CombatManager.Instance.History.Entries
			.OfType<CardPlayFinishedEntry>()
			.Count(entry => entry.CardPlay.Card.Owner?.NetId == ownerId && matches(entry.CardPlay.Card));
	}
}
