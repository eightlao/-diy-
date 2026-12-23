namespace HextechRunesrzdiy180;

/// <summary>
/// 斋戒（RzdiyHex135Rune「获得一张斋戒（能耗减一）」）：一比一复刻《杀戮尖塔 1》Fasting。
/// 原版 2 费能力牌：获得 3 点力量与 3 点敏捷；每回合开始时少获得 1 点能量；升级后力量/敏捷各 +1（3→4）。
/// 本符文加入的是降 1 费后的基础版（1 费，力量/敏捷 3）。
/// 卡面 sts1_fasting_art.png；ModelId 规则下本地化键为 RZDIY_HEX135_CARD 与 RZDIY_HEX135_POWER。
/// </summary>
public sealed class RzdiyHex135Card : HextechOwnerPoolTokenCard
{
	public override string PortraitPath => "res://HextechRunesrzdiy180/images/cards/sts1_fasting_art.png";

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
