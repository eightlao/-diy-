namespace HextechRunesrzdiy180;

/// <summary>「鸟面瓮」（通用）：每打出一张能力牌，回复 2 点生命。</summary>
public sealed class RzdiyHex017Rune : PackHexRune
{
	private const decimal HealPerPowerCard = 2m;

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Card.Owner != Owner || cardPlay.Card.Type != CardType.Power || Owner.Creature.IsDead)
		{
			return;
		}

		Flash();
		await CreatureCmd.Heal(Owner.Creature, HealPerPowerCard);
	}
}
