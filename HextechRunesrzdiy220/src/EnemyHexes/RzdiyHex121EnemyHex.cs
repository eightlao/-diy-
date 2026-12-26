namespace HextechRunesrzdiy220;

/// <summary>敌方「自动防御」：敌人回合结束时，没有格挡的敌人获得 5/10/15 点格挡；多人时数值按玩家数放大。</summary>
public sealed class RzdiyHex121EnemyPower : EnemyHexPower
{
	public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side != CombatSide.Enemy
			|| Owner.IsDead
			|| Owner.CombatState is not { } combatState
			|| !EnemyHexRules.IsLeadInstance(this))
		{
			return;
		}

		foreach (Creature enemy in combatState.Enemies.Where(static enemy => enemy.IsAlive).ToList())
		{
			if (participants.Contains(enemy) && enemy.Block <= 0)
			{
				await CreatureCmd.GainBlock(enemy, EnemyHexRules.ScaleShieldByPlayerCount(combatState, Amount), ValueProp.Unpowered, null);
			}
		}
	}
}
