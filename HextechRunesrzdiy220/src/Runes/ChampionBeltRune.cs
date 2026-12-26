namespace HextechRunesrzdiy220;

/// <summary>「冠军腰带」（通用）：你给予敌人易伤时，额外给予 1 层虚弱。</summary>
public sealed class ChampionBeltRune : PackHexRune
{
	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new PowerVar<WeakPower>(1m)
	];

	public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
	{
		if (Owner.Creature.IsDead
			|| amount <= 0m
			|| power is not VulnerablePower
			|| power.Owner.Side != CombatSide.Enemy
			|| applier != Owner.Creature)
		{
			return;
		}

		Flash([power.Owner]);
		await PowerCmd.Apply<WeakPower>(choiceContext, power.Owner, DynamicVars.Weak.BaseValue, Owner.Creature, cardSource);
	}
}
