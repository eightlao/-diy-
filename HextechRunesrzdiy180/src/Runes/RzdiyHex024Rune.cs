namespace HextechRunesrzdiy180;

/// <summary>「好奇」（通用）：每打出一张能力牌，获得 2 点力量。</summary>
public sealed class RzdiyHex024Rune : PackHexRune
{
	private const decimal StrengthPerPowerCard = 2m;

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Player != Owner
			|| cardPlay.Card.Type != CardType.Power
			|| Owner.Creature.IsDead
			|| CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}

		Flash();
		await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, StrengthPerPowerCard, Owner.Creature, cardPlay.Card);
	}
}
