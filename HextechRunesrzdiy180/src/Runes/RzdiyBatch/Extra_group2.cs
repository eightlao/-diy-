namespace HextechRunes;

/// <summary>
/// 机械降神（Deus Ex Machina，StS1 观者稀有技能，1:1 移植）：无法打出；抽到这张牌时，
/// 将 2 张（升级 3 张）奇迹加入手牌，并消耗这张牌。
/// 卡图：assets/images/cards/sts1_deusExMachina_art.png（StS1 官方原版卡面）。
/// </summary>
public sealed class DeusExMachinaCard : HextechOwnerPoolTokenCard
{
	public override string PortraitPath => "res://HextechRunesrzdiy180/images/cards/sts1_deusExMachina_art.png";

	public override IEnumerable<CardKeyword> CanonicalKeywords =>
	[
		CardKeyword.Unplayable,
		CardKeyword.Exhaust
	];

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new CardsVar(2)
	];

	public DeusExMachinaCard()
		: base(-1, CardType.Skill, CardRarity.Token, TargetType.None, shouldShowInCardLibrary: true)
	{
	}

	// 与原版 Void 一样由牌自己监听抽牌（牌在战斗牌堆中即是 Hook 监听者）。
	public override async Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
	{
		if (card != this || Owner == null || Owner.Creature.IsDead)
		{
			return;
		}

		HextechCombatState? combatState = Owner.Creature.CombatState;
		if (combatState == null)
		{
			return;
		}

		int count = DynamicVars.Cards.IntValue;
		List<CardModel> miracles = new(count);
		for (int i = 0; i < count; i++)
		{
			miracles.Add(combatState.CreateCard<MiracleCard>(Owner));
		}

		await HextechCardGeneration.AddGeneratedCardsToCombat(miracles, PileType.Hand, addedByPlayer: true);
		await CardCmd.Exhaust(choiceContext, this);
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Cards.UpgradeValueBy(1m);
	}
}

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
