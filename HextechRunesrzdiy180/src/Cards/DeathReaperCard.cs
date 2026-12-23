namespace HextechRunesrzdiy180;

/// <summary>「死亡收割」：对所有敌人造成伤害，回复等同于未被格挡伤害的生命。移植自《杀戮尖塔》战士的 Reaper。</summary>
public sealed class DeathReaperCard : HextechOwnerPoolTokenCard
{
	public override string PortraitPath => PackAssets.CardImages + "deathReaperCard.png";

	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DamageVar(4m, ValueProp.Move)
	];

	public DeathReaperCard()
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

		decimal heal = attack.Results
			.SelectMany(static results => results)
			.Sum(static result => result.UnblockedDamage);
		if (heal > 0m)
		{
			await CreatureCmd.Heal(Owner.Creature, heal);
		}
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Damage.UpgradeValueBy(1m);
	}
}
