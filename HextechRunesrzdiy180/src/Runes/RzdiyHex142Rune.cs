namespace HextechRunesrzdiy180;

/// <summary>「剐鳞」（猎人）：你每打出一张小刀，获得 1 点精准。</summary>
public sealed class RzdiyHex142Rune : PackHexRune
{
	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Shiv>()
	];

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Card.Owner != Owner || !cardPlay.Card.Tags.Contains(CardTag.Shiv) || Owner.Creature.IsDead)
		{
			return;
		}

		Flash();
		await PowerCmd.Apply<AccuracyPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, null);
	}
}
