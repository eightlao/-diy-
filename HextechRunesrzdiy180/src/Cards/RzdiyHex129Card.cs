namespace HextechRunesrzdiy180;

/// <summary>
/// 散热片（RzdiyHex129Rune「将一张散热片加入牌组（能耗减一）」）：一比一复刻《杀戮尖塔 1》Heatsink。
/// 原版 1 费能力牌：每当你打出一张能力牌，抽 1 张牌；升级后抽 2 张牌。
/// 本符文加入的是降 1 费后的基础版（0 费，抽 1 张）；卡面 sts1_heatsinks_art.png。
/// ModelId 规则下本地化键为 RZDIY_HEX129_CARD 与 RZDIY_HEX129_POWER。
/// </summary>
public sealed class RzdiyHex129Card : HextechOwnerPoolTokenCard
{
	public override string PortraitPath => "res://HextechRunesrzdiy180/images/cards/sts1_heatsinks_art.png";

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new CardsVar(1)
	];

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
