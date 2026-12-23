namespace HextechRunesrzdiy180;

/// <summary>
/// 散热片能力：每当你打出一张能力牌，抽 X 张牌（X = Amount）。
/// 照原版 StormPower/SubroutinePower 的 Data 记账法：在 BeforeCardPlayed 记下当时已生效的 Amount，只在
/// 出牌前就已存在的本能力才触发，从而不会因为打出「散热片」自身而抽牌（塔一行为）。
/// </summary>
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
