namespace HextechRunesrzdiy180;

/// <summary>「散热片」：每当你打出一张能力牌时抽牌。</summary>
/// <remarks>与原版「雷暴」相同，在打出前记下层数、打出后按记下的层数抽，所以打出散热片自己不会抽牌。</remarks>
public sealed class RzdiyHex129Power : PowerModel
{
	private sealed class Data
	{
		public readonly Dictionary<CardModel, int> AmountsForPlayedCards = new();
	}

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override object InitInternalData() => new Data();

	public override Task BeforeCardPlayed(CardPlay cardPlay)
	{
		if (cardPlay.Card.Owner != Owner.Player || cardPlay.Card.Type != CardType.Power)
		{
			return Task.CompletedTask;
		}

		GetInternalData<Data>().AmountsForPlayedCards.Add(cardPlay.Card, Amount);
		return Task.CompletedTask;
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Card.Owner == Owner.Player
			&& GetInternalData<Data>().AmountsForPlayedCards.Remove(cardPlay.Card, out int draw)
			&& draw > 0)
		{
			Flash();
			await CardPileCmd.Draw(choiceContext, draw, Owner.Player);
		}
	}
}
