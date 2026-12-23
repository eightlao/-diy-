namespace HextechRunesrzdiy180;

/// <summary>你每打出一张能力牌，获得两点力量</summary>
public sealed partial class RzdiyHex024Rune : RzdiyHexBatchRune
{
	private const decimal StrengthPerPowerCard = 2m;


	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Player != Owner
			|| cardPlay.Card.Type != CardType.Power
			|| Owner.Creature.IsDead
			|| Owner.Creature.CombatState == null
			|| CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}

		Flash();
		await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, StrengthPerPowerCard, Owner.Creature, cardPlay.Card);
	}
}
