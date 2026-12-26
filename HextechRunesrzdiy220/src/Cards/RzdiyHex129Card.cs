namespace HextechRunesrzdiy220;

/// <summary>「散热片」：每当你打出一张能力牌时抽牌。移植自《杀戮尖塔》故障机器人的 Heatsinks，耗能比原版少 1。</summary>
public sealed class RzdiyHex129Card : HextechOwnerPoolTokenCard
{
	public override string PortraitPath => PackAssets.CardImages + "sts1_heatsinks_art.png";

	protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];

	public RzdiyHex129Card()
		: base(0, CardType.Power, CardRarity.Token, TargetType.Self, shouldShowInCardLibrary: true)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<RzdiyHex129Power>(choiceContext, Owner.Creature, DynamicVars.Cards.BaseValue, Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Cards.UpgradeValueBy(1m);
	}
}
