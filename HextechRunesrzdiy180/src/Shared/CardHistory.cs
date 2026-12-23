namespace HextechRunesrzdiy180;

/// <summary>从原版战斗历史里统计已打出的牌。历史由原版维护，读档和联机时各端一致，不需要自己计数。</summary>
internal static class CardHistory
{
	/// <summary>本场战斗中该玩家打完的、满足条件的牌数。</summary>
	internal static int CountPlayed(Player owner, Func<CardModel, bool> matches)
	{
		return CombatManager.Instance.History.Entries
			.OfType<CardPlayFinishedEntry>()
			.Count(entry => entry.CardPlay.Card.Owner?.NetId == owner.NetId && matches(entry.CardPlay.Card));
	}

	internal static int CountShivsPlayed(Player owner)
	{
		return CountPlayed(owner, static card => card.Tags.Contains(CardTag.Shiv));
	}
}
