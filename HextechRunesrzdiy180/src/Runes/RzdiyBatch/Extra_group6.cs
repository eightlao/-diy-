namespace HextechRunes;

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

/// <summary>
/// 散热片能力：每当你打出一张能力牌，抽 X 张牌（X = Amount）。
/// 照原版 StormPower/SubroutinePower 的 Data 记账法：在 BeforeCardPlayed 记下当时已生效的 Amount，只在
/// 出牌前就已存在的本能力才触发，从而不会因为打出「散热片」自身而抽牌（塔一行为）。
/// </summary>
public sealed class RzdiyHex129Power : PowerModel
{
	private sealed class Data
	{
		public readonly Dictionary<CardModel, int> AmountsForPlayedCards = new();
	}

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override object InitInternalData() => new Data();

	public override Task BeforeCardPlayed(CardPlay cardPlay)
	{
		if (cardPlay.Card.Owner != Owner.Player || cardPlay.Card.Type != CardType.Power)
		{
			return Task.CompletedTask;
		}

		GetInternalData<Data>().AmountsForPlayedCards.Add(cardPlay.Card, Amount);
		return Task.CompletedTask;
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Card.Owner == Owner.Player
			&& GetInternalData<Data>().AmountsForPlayedCards.Remove(cardPlay.Card, out int draw)
			&& draw > 0)
		{
			Flash();
			await CardPileCmd.Draw(choiceContext, draw, Owner.Player);
		}
	}
}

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

/// <summary>
/// 斋戒的能量惩罚：每回合开始时（AfterEnergyReset，能量已重置后）少获得 1 点能量；多层时按层数扣减。
/// 对应塔一 Fasting「Gain 1 less Energy at the start of each turn」。
/// </summary>
public sealed class RzdiyHex135Power : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override async Task AfterEnergyReset(Player player)
	{
		if (player == Owner.Player)
		{
			await PlayerCmd.LoseEnergy(Amount, player);
		}
	}
}
/// <summary>
/// 撵轧（RzdiyHex127Rune）专用“本回合失去力量”包装：OriginModel 指向该海克斯，
/// 使临时力量层的悬停来源显示为「撵轧」而不是借用的药水/牌；机制与原版 TemporaryStrengthPower 完全一致。
/// </summary>
public sealed class RzdiyHex127TemporaryStrengthPower : TemporaryStrengthPower
{
	public override AbstractModel OriginModel => ModelDb.Relic<RzdiyHex127Rune>();

	protected override bool IsPositive => false;
}