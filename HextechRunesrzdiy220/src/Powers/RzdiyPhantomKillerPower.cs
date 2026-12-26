namespace HextechRunesrzdiy220;

/// <summary>「幻影杀手」的「幻影」：下个自己回合开始时，获得等量层数的「双倍伤害」并移除（塔一 Phantasmal Killer）。</summary>
public sealed class RzdiyPhantomKillerPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		if (participants.Contains(Owner))
		{
			await PowerCmd.Apply<DoubleDamagePower>(new ThrowingPlayerChoiceContext(), Owner, Amount, Owner, null);
			await PowerCmd.Remove(this);
		}
	}
}
