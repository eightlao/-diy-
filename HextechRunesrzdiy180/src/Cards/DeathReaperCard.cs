namespace HextechRunesrzdiy180;

/// <summary>
/// 死亡收割（自定义 Token 攻击牌）：2 费，对所有敌人造成 4（升级 5）点伤害，回复等同于未被格挡伤害的生命，消耗。
/// 对应《杀戮尖塔 1》铁甲战士的 Reaper。
/// </summary>
public sealed class DeathReaperCard : HextechOwnerPoolTokenCard
{
	// 卡面：Slay the Spire 1 铁甲战士「Reaper」官方卡图（Red-Reaper-Art.png，wiki.gg，裁为 250×190）。
	public override string PortraitPath => PackAssets.DeathReaperCardPortraitPath;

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
		HextechCombatState? combatState = Owner.Creature.CombatState;
		if (combatState == null)
		{
			return;
		}

		AttackCommand attack = DamageCmd.Attack(DynamicVars.Damage.BaseValue)
			.FromCard(this, cardPlay)
			.TargetingAllOpponents(combatState);
		await attack.Execute(choiceContext);

		// 回复“未被格挡伤害”：只取实际打进生命的 UnblockedDamage（不含 overkill）。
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
