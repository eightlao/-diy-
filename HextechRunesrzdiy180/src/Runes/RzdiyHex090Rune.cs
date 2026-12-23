namespace HextechRunesrzdiy180;

/// <summary>你的启动流程额外会使你抽四张牌，获得三点能量，恢复两点生命，获得一点集中，拾起时将一张启动流程加入牌组</summary>
public sealed partial class RzdiyHex090Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<BootSequence>()
	];
	protected override bool IsRoleAllowed(Player player) => IsDefectPlayer(player);

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<BootSequence>(1);
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Card is not BootSequence
			|| cardPlay.Card.Owner != Owner
			|| Owner.Creature.IsDead
			|| Owner.Creature.CombatState == null)
		{
			return;
		}

		Flash();
		await CardPileCmd.Draw(choiceContext, 4m, Owner, fromHandDraw: false);
		await PlayerCmd.GainEnergy(3m, Owner);
		await CreatureCmd.Heal(Owner.Creature, 2m);
		await PowerCmd.Apply<FocusPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, cardPlay.Card);
	}
}
