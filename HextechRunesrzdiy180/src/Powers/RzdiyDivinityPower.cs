namespace HextechRunesrzdiy180;

/// <summary>
/// 009「神格」：STS1 观者 Divinity。持有时你的攻击造成三倍伤害，在你（参与）的回合结束时移除。
/// </summary>
public sealed class RzdiyDivinityPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
	{
		if (dealer != Owner && !Owner.Pets.Contains(dealer))
		{
			return 1m;
		}

		if (!props.IsPoweredAttack() || cardSource == null)
		{
			return 1m;
		}

		return 3m;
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
		RzdiyDivinityFeedback.Stop();
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		RzdiyDivinityFeedback.Stop();
		return Task.CompletedTask;
	}
}
