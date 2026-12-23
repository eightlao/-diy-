namespace HextechRunesrzdiy180;

internal static class HextechKnifeHelper
{
	public static bool IsShivLike(CardModel? card, Player? owner)
	{
		return card != null && card.Tags.Contains(CardTag.Shiv);
	}
}
