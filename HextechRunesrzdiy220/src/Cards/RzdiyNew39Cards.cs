using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Localization;

namespace HextechRunesrzdiy220;

/// <summary>「点穴」：给予一名敌人虚弱和易伤。</summary>
public sealed class RzdiyAcupointCard : HextechOwnerPoolTokenCard
{
	public override string PortraitPath => PackAssets.CardImages + "sts1_pressurePoints_art.png";

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new PowerVar<WeakPower>(2m),
		new PowerVar<VulnerablePower>(2m)
	];

	public RzdiyAcupointCard()
		: base(1, CardType.Skill, CardRarity.Token, TargetType.AnyEnemy, shouldShowInCardLibrary: true)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target);
		await PowerCmd.Apply<WeakPower>(choiceContext, cardPlay.Target, DynamicVars["WeakPower"].BaseValue, Owner.Creature, this);
		await PowerCmd.Apply<VulnerablePower>(choiceContext, cardPlay.Target, DynamicVars["VulnerablePower"].BaseValue, Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		DynamicVars["WeakPower"].UpgradeValueBy(1m);
		DynamicVars["VulnerablePower"].UpgradeValueBy(1m);
	}
}

/// <summary>「幽灵铠甲」：获得格挡，虚无。</summary>
public sealed class RzdiyGhostlyArmorCard : HextechOwnerPoolTokenCard
{
	public override string PortraitPath => PackAssets.CardImages + "sts1_ghostlyArmor_art.png";

	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Ethereal];

	protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(10m, ValueProp.Move)];

	public RzdiyGhostlyArmorCard()
		: base(1, CardType.Skill, CardRarity.Token, TargetType.Self, shouldShowInCardLibrary: true)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await CreatureCmd.GainBlock(Owner.Creature, DynamicVars["Block"].BaseValue, ValueProp.Move, cardPlay);
	}

	protected override void OnUpgrade()
	{
		DynamicVars["Block"].UpgradeValueBy(3m);
	}
}

/// <summary>「递归」：获得集中，抽一张牌。消耗。</summary>
public sealed class RzdiyRecursionCard : HextechOwnerPoolTokenCard
{
	public override string PortraitPath => PackAssets.CardImages + "sts1_recursion_art.png";

	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new PowerVar<FocusPower>(1m),
		new CardsVar(1)
	];

	public RzdiyRecursionCard()
		: base(1, CardType.Skill, CardRarity.Token, TargetType.Self, shouldShowInCardLibrary: true)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<FocusPower>(choiceContext, Owner.Creature, DynamicVars["FocusPower"].BaseValue, Owner.Creature, this);
		await CardPileCmd.Draw(choiceContext, DynamicVars["Cards"].IntValue, Owner);
	}

	protected override void OnUpgrade()
	{
		DynamicVars["FocusPower"].UpgradeValueBy(1m);
	}
}

/// <summary>「裂变」：激发并存掉你所有充能球，每颗珠抽一张牌并获得一点能量。</summary>
public sealed class RzdiyFissionCard : HextechOwnerPoolTokenCard
{
	public override string PortraitPath => PackAssets.CardImages + "sts1_fission_art.png";

	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	public RzdiyFissionCard()
		: base(1, CardType.Skill, CardRarity.Token, TargetType.Self, shouldShowInCardLibrary: true)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (Owner.PlayerCombatState is not { OrbQueue: { } queue } || Owner.Creature.IsDead)
		{
			return;
		}

		int count = queue.Orbs.Count;
		for (int i = 0; i < count; i++)
		{
			await OrbCmd.EvokeNext(choiceContext, Owner);
		}

		if (count > 0)
		{
			await PlayerCmd.GainEnergy(count, Owner);
			await CardPileCmd.Draw(choiceContext, count, Owner);
		}
	}

	protected override void OnUpgrade()
	{
		EnergyCost.UpgradeBy(-1);
	}
}

/// <summary>「璠祭」：对所有敌人造成伤害，并将一张灼伤放入弃牌堆。</summary>
public sealed class RzdiyImmolateCard : HextechOwnerPoolTokenCard
{
	public override string PortraitPath => PackAssets.CardImages + "sts1_immolate_art.png";

	protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(21m, ValueProp.Move)];

	public RzdiyImmolateCard()
		: base(2, CardType.Attack, CardRarity.Token, TargetType.AllEnemies, shouldShowInCardLibrary: true)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (Owner.Creature.CombatState is not { } combatState)
		{
			return;
		}

		AttackCommand attack = DamageCmd.Attack(DynamicVars.Damage.BaseValue)
			.FromCard(this, cardPlay)
			.TargetingAllOpponents(combatState);
		await attack.Execute(choiceContext);
		if (Owner.Creature.IsAlive)
		{
			CardModel burn = combatState.CreateCard<Burn>(Owner);
			await CardPileCmd.Add(burn, PileType.Discard);
		}
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Damage.UpgradeValueBy(7m);
	}
}

/// <summary>「幻影杀手」：这个回合你造成的攻击伤害翻倍。</summary>
public sealed class RzdiyPhantomKillerCard : HextechOwnerPoolTokenCard
{
	public override string PortraitPath => PackAssets.CardImages + "sts1_phantasmalKiller_art.png";

	public RzdiyPhantomKillerCard()
		: base(1, CardType.Skill, CardRarity.Token, TargetType.Self, shouldShowInCardLibrary: true)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<RzdiyPhantomKillerPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		EnergyCost.UpgradeBy(-1);
	}
}

/// <summary>「搜寻」：从抽牌堆选择至多两张牌放入手牌。消耗。</summary>
public sealed class RzdiySeekCard : HextechOwnerPoolTokenCard
{
	private static readonly LocString SelectSeekPrompt = new("card_selection", "RZDIY_HEX184_PICK_SEEK");

	public override string PortraitPath => PackAssets.CardImages + "sts1_seek_art.png";

	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	public RzdiySeekCard()
		: base(1, CardType.Skill, CardRarity.Token, TargetType.Self, shouldShowInCardLibrary: true)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (Owner.PlayerCombatState is not { DrawPile: { } drawPile } || Owner.Creature.IsDead)
		{
			return;
		}

		if (drawPile.Cards.Count == 0)
		{
			return;
		}

		List<CardModel> selected = (await CardSelectCmd.FromCombatPile(
				choiceContext,
				drawPile,
				Owner,
				new CardSelectorPrefs(SelectSeekPrompt, 1, Math.Min(2, drawPile.Cards.Count)),
				static card => card.Pile?.Type == PileType.Draw))
			.ToList();
		foreach (CardModel card in selected)
		{
			await CardPileCmd.Add(card, PileType.Hand);
		}
	}

	protected override void OnUpgrade()
	{
		EnergyCost.UpgradeBy(-1);
	}
}

/// <summary>「洞察」（StS1 Insight）：保留、消耗，抽 2 张牌。</summary>
public sealed class RzdiyInsightCard : HextechOwnerPoolTokenCard
{
	public override string PortraitPath => PackAssets.CardImages + "sts1_insight_art.png";

	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];

	protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2)];

	public RzdiyInsightCard()
		: base(0, CardType.Skill, CardRarity.Token, TargetType.Self, shouldShowInCardLibrary: true)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await CardPileCmd.Draw(choiceContext, DynamicVars["Cards"].IntValue, Owner);
	}

	protected override void OnUpgrade()
	{
		DynamicVars["Cards"].UpgradeValueBy(1m);
	}
}
