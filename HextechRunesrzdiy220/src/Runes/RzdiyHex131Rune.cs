namespace HextechRunesrzdiy220;

/// <summary>「整备完毕」（猎人）：你的所有基础牌获得奇巧。</summary>
public sealed class RzdiyHex131Rune : PackHexRune
{
	public override Task AfterObtained()
	{
		List<CardModel> basics = Owner.Deck.Cards.Where(LacksSly).ToList();
		if (basics.Count > 0)
		{
			Flash();
			foreach (CardModel card in basics)
			{
				CardCmd.ApplyKeyword(card, CardKeyword.Sly);
			}
		}

		return Task.CompletedTask;
	}

	public override Task AfterCardEnteredCombat(CardModel card)
	{
		if (card.Owner == Owner && LacksSly(card))
		{
			card.AddKeyword(CardKeyword.Sly);
		}

		return Task.CompletedTask;
	}

	public override bool TryModifyKeywordsInCombat(CardModel card, ISet<CardKeyword> keywords)
	{
		return card.Owner == Owner && card.Rarity == CardRarity.Basic && keywords.Add(CardKeyword.Sly);
	}

	private static bool LacksSly(CardModel card)
	{
		return card.Rarity == CardRarity.Basic && !card.Keywords.Contains(CardKeyword.Sly);
	}
}
