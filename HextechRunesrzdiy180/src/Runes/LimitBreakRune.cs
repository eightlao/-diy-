namespace HextechRunesrzdiy180;

/// <summary>「突破极限」（战士）：你的回合结束时，力量翻倍。</summary>
public sealed class LimitBreakRune : PackHexRune
{
	public override async Task BeforeTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side != Owner.Creature.Side || Owner.Creature.IsDead)
		{
			return;
		}

		int strength = Owner.Creature.GetPowerAmount<StrengthPower>();
		if (strength > 0)
		{
			Flash();
			await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, strength, Owner.Creature, null);
		}
	}
}
