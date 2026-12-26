namespace HextechRunesrzdiy220;

/// <summary>「强力护盾」（通用）：回合结束时，如果你的格挡不足 16 点，补至 16 点。</summary>
public sealed class RzdiyHex139Rune : PackHexRune
{
	private const int MinimumBlock = 16;

	public override Task AfterTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		Creature creature = Owner.Creature;

		// 敌方「强力护盾」会把不低于 16 点的格挡改为 15 点，它在场时只结算敌方那一条。
		if (side != creature.Side
			|| creature.IsDead
			|| creature.Block >= MinimumBlock
			|| RzdiyHex140EnemyPower.IsPresent(creature.CombatState))
		{
			return Task.CompletedTask;
		}

		Flash([creature]);

		// 直接补差额，不算作“获得格挡”，不受格挡加成影响。
		creature.GainBlockInternal(MinimumBlock - creature.Block);
		return Task.CompletedTask;
	}
}
