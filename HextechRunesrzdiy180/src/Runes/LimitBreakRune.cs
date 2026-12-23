namespace HextechRunesrzdiy180;

/// <summary>突破极限（铁甲战士，棱彩）：你的回合结束时，将你的力量翻倍。</summary>
public sealed class LimitBreakRune : HextechRelicBase
{

	public override bool IsAvailableForPlayer(Player player)
	{
		return IsIroncladPlayer(player);
	}

	public override async Task BeforeTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side != Owner.Creature.Side
			|| Owner.Creature.IsDead
			|| Owner.Creature.CombatState == null)
		{
			return;
		}

		int strength = Owner.Creature.GetPowerAmount<StrengthPower>();
		if (strength <= 0)
		{
			return;
		}

		Flash([Owner.Creature]);
		await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, strength, Owner.Creature, null);
	}
}
