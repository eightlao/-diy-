namespace HextechRunesrzdiy180;

/// <summary>
/// 冠军腰带（通用，白银）：每当你给予敌人易伤时，再对其施加 1 层虚弱。
/// </summary>
public sealed class ChampionBeltRune : HextechRelicBase
{
	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new PowerVar<WeakPower>(1m)
	];


	public override bool IsAvailableForPlayer(Player player)
	{
		return true;
	}

	public override Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
	{
		if (Owner.Creature.IsDead
			|| power is not VulnerablePower
			|| power.Owner.Side != CombatSide.Enemy
			|| applier != Owner.Creature
			|| amount <= 0m)
		{
			return Task.CompletedTask;
		}

		Flash([power.Owner]);
		return PowerCmd.Apply<WeakPower>(choiceContext, power.Owner, DynamicVars.Weak.BaseValue, Owner.Creature, cardSource);
	}
}
