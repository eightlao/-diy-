namespace HextechRunesrzdiy180;

/// <summary>「耗尽」：获得集中，失去 1 个充能球栏位。移植自《杀戮尖塔》故障机器人的 Consume，耗能比原版少 1。</summary>
public sealed class RzdiyConsumeCard : HextechOwnerPoolTokenCard
{
	public override string PortraitPath => PackAssets.CardImages + "sts1_consume_art.png";

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new PowerVar<FocusPower>(2m),
		new DynamicVar("OrbSlots", 1m)
	];

	public RzdiyConsumeCard()
		: base(1, CardType.Skill, CardRarity.Token, TargetType.Self, shouldShowInCardLibrary: true)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
		await PowerCmd.Apply<FocusPower>(choiceContext, Owner.Creature, DynamicVars["FocusPower"].BaseValue, Owner.Creature, this);
		OrbCmd.RemoveSlots(Owner, DynamicVars["OrbSlots"].IntValue);
	}

	protected override void OnUpgrade()
	{
		DynamicVars["FocusPower"].UpgradeValueBy(1m);
	}
}
