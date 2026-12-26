namespace HextechRunesrzdiy220;

/// <summary>「斋戒」：获得力量和敏捷，每回合少获得 1 点能量。移植自《杀戮尖塔》观者的 Fasting，耗能比原版少 1。</summary>
public sealed class RzdiyHex135Card : HextechOwnerPoolTokenCard
{
	public override string PortraitPath => PackAssets.CardImages + "sts1_fasting_art.png";

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new PowerVar<StrengthPower>(3m),
		new PowerVar<DexterityPower>(3m)
	];

	public RzdiyHex135Card()
		: base(1, CardType.Power, CardRarity.Token, TargetType.Self, shouldShowInCardLibrary: true)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, DynamicVars.Strength.BaseValue, Owner.Creature, this);
		await PowerCmd.Apply<DexterityPower>(choiceContext, Owner.Creature, DynamicVars.Dexterity.BaseValue, Owner.Creature, this);
		await PowerCmd.Apply<RzdiyHex135Power>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Strength.UpgradeValueBy(1m);
		DynamicVars.Dexterity.UpgradeValueBy(1m);
	}
}
