namespace HextechRunesrzdiy180;

/// <summary>敌方「孤注一掷」：敌方回合开始时，所有敌人获得 25/45/120 点格挡和「孤注一掷」；多人时数值按玩家数放大。</summary>
public sealed class RzdiyHex120EnemyPower : EnemyHexPower
{
	// 用回合开始之后的钩子：上一回合的格挡此时已经清空，新格挡能留到玩家回合。
	public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		if (side != CombatSide.Enemy || Owner.IsDead || !EnemyHexRules.IsLeadInstance(this))
		{
			return;
		}

		PlayerChoiceContext choiceContext = new ThrowingPlayerChoiceContext();
		Flash();
		foreach (Creature enemy in combatState.Enemies.Where(static enemy => enemy.IsAlive).ToList())
		{
			await CreatureCmd.GainBlock(enemy, EnemyHexRules.ScaleShieldByPlayerCount(combatState, Amount), ValueProp.Unpowered, null);
			if (enemy.GetPower<TheGambitPower>() == null)
			{
				await PowerCmd.Apply<TheGambitPower>(choiceContext, enemy, 1m, Owner, null);
			}
		}
	}
}
