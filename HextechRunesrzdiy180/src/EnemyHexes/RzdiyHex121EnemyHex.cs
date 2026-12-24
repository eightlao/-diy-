namespace HextechRunesrzdiy180;

/// <summary>敌方「自动防御」：玩家回合结束时，没有格挡的玩家获得 5/10/15 点格挡；多人时数值按玩家数放大。</summary>
public sealed class RzdiyHex121EnemyPower : EnemyHexPower
{
	public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side != CombatSide.Player
			|| Owner.IsDead
			|| Owner.CombatState is not { } combatState
			|| !EnemyHexRules.IsLeadInstance(this))
		{
			return;
		}

		foreach (Player player in EnemyHexRules.GetAlivePlayers(combatState).ToList())
		{
			if (participants.Contains(player.Creature) && player.Creature.Block <= 0)
			{
				await CreatureCmd.GainBlock(player.Creature, EnemyHexRules.ScaleShieldByPlayerCount(combatState, Amount), ValueProp.Unpowered, null);
			}
		}
	}
}
