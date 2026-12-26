namespace HextechRunesrzdiy220;

/// <summary>「幻影杀手」：这个回合你造成的攻击伤害翻倍，玩家回合结束时移除。</summary>
public sealed class RzdiyPhantomKillerPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Single;

	public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
	{
		return dealer == Owner && props.IsPoweredAttack() ? 2m : 1m;
	}

	public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side == CombatSide.Player)
		{
			await PowerCmd.Remove(this);
		}
	}
}
