namespace HextechRunesrzdiy220;

/// <summary>「奇迹」：获得能量。由 <see cref="DeusExMachinaCard"/> 生成，移植自《杀戮尖塔》观者的 Miracle。</summary>
public sealed class MiracleCard : HextechOwnerPoolTokenCard
{
	public override string PortraitPath => PackAssets.CardImages + "sts1_miracle_art.png";

	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];

	protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(1)];

	public MiracleCard()
		: base(0, CardType.Skill, CardRarity.Token, TargetType.Self, shouldShowInCardLibrary: true)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Energy.UpgradeValueBy(1m);
	}
}
