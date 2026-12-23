namespace HextechRunesrzdiy180;

/// <summary>每当你打出一张小刀，获得一点精准</summary>
public sealed partial class RzdiyHex142Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Shiv>()
	];
	protected override bool IsRoleAllowed(Player player) => IsSilentPlayer(player);

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (Owner.Creature.IsDead
			|| cardPlay.Card.Owner != Owner
			|| !HextechKnifeHelper.IsShivLike(cardPlay.Card, Owner))
		{
			return;
		}

		Flash();
		await PowerCmd.Apply<AccuracyPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, null);
	}
}
