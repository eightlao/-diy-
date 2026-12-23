namespace HextechRunesrzdiy180;

/// <summary>你每打出一张能力牌，恢复两点生命</summary>
public sealed partial class RzdiyHex017Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Card.Owner != Owner || cardPlay.Card.Type != CardType.Power || Owner.Creature.IsDead)
		{
			return;
		}

		Flash();
		await CreatureCmd.Heal(Owner.Creature, 2m);
	}
}
