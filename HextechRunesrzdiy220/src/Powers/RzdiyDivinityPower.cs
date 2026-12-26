namespace HextechRunesrzdiy220;

/// <summary>「神格」：你的攻击造成三倍伤害，回合结束时移除。移植自《杀戮尖塔》观者的 Divinity。</summary>
public sealed class RzdiyDivinityPower : PowerModel
{
	private const decimal DamageMultiplier = 3m;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
	{
		return cardSource != null
			&& dealer != null
			&& (dealer == Owner || Owner.Pets.Contains(dealer))
			&& props.IsPoweredAttack()
				? DamageMultiplier
				: 1m;
	}

	public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (participants.Contains(Owner))
		{
			await PowerCmd.Remove(this);
		}
	}

	public override Task AfterRemoved(Creature oldOwner)
	{
		RzdiyDivinityFeedback.Stop(oldOwner.Player);
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		RzdiyDivinityFeedback.Stop(Owner.Player);
		return Task.CompletedTask;
	}
}
