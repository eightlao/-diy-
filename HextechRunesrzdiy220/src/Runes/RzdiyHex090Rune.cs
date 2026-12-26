namespace HextechRunesrzdiy220;

/// <summary>「升级：启动流程」（故障机器人）：拾起时获得一张启动流程；打出启动流程后，额外回复 5 点生命、抽 4 张牌、获得 3 点能量、获得 2 个充能球位，并获得 1 点集中。</summary>
public sealed class RzdiyHex090Rune : PackHexRune
{
	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<BootSequence>()
	];

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<BootSequence>(1);
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Card is not BootSequence || cardPlay.Card.Owner != Owner || Owner.Creature.IsDead)
		{
			return;
		}

		Flash();
		await CreatureCmd.Heal(Owner.Creature, 5m);
		await CardPileCmd.Draw(choiceContext, 4m, Owner);
		await PlayerCmd.GainEnergy(3m, Owner);
		await OrbCmd.AddSlots(Owner, 2);
		await PowerCmd.Apply<FocusPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, cardPlay.Card);
	}
}
