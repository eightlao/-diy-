namespace HextechRunesrzdiy180;

/// <summary>
/// 奇迹（Miracle，StS1 无色特殊技能，1:1 移植）：0 费，保留，消耗；获得 1 点能量（升级 2 点）。
/// 由机械降神抽到时生成。卡图：assets/images/cards/sts1_miracle_art.png（StS1 官方原版卡面）。
/// </summary>
public sealed class MiracleCard : HextechOwnerPoolTokenCard
{
	public override string PortraitPath => "res://HextechRunesrzdiy180/images/cards/sts1_miracle_art.png";

	public override IEnumerable<CardKeyword> CanonicalKeywords =>
	[
		CardKeyword.Retain,
		CardKeyword.Exhaust
	];

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new EnergyVar(1)
	];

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
