namespace HextechRunesrzdiy180;

/// <summary>你的所有基础牌获得奇巧</summary>
public sealed partial class RzdiyHex131Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => IsSilentPlayer(player);

	public override async Task AfterObtained()
	{
		List<CardModel> basics = Owner.Deck.Cards
			.Where(static card => card.Rarity == CardRarity.Basic && !card.Keywords.Contains(CardKeyword.Sly))
			.ToList();
		if (basics.Count == 0)
		{
			return;
		}

		Flash();
		foreach (CardModel card in basics)
		{
			CardCmd.ApplyKeyword(card, CardKeyword.Sly);
		}
		await Task.CompletedTask;
	}

	public override Task AfterCardEnteredCombat(CardModel card)
	{
		if (card.Owner == Owner && card.Rarity == CardRarity.Basic && !card.Keywords.Contains(CardKeyword.Sly))
		{
			card.AddKeyword(CardKeyword.Sly);
		}

		return Task.CompletedTask;
	}

	public override bool TryModifyKeywordsInCombat(CardModel card, ISet<CardKeyword> keywords)
	{
		if (card.Owner != Owner || card.Rarity != CardRarity.Basic)
		{
			return false;
		}

		return keywords.Add(CardKeyword.Sly);
	}
}
