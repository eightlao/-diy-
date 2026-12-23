namespace HextechRunesrzdiy180;

/// <summary>回合结束时，若你的护甲不足16，将其修改至16点</summary>
public sealed partial class RzdiyHex139Rune : RzdiyHexBatchRune
{
	private const int MinimumBlock = 16;

	protected override bool IsRoleAllowed(Player player) => true;

	public override Task AfterTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side != Owner.Creature.Side || Owner.Creature.IsDead)
		{
			return Task.CompletedTask;
		}

		// round147：敌方 140「强力护盾」同时在场时固定由 140 接管（≥16→15），139 不再先补16再被压回15。
		// 消除对 AfterSideTurnEnd 监听器顺序的隐式依赖（两人同时持有时的一次结算结果必须全局一致）。
		if (RzdiyHexShieldCompat.EnemyShield140Active(Owner.Creature.CombatState))
		{
			return Task.CompletedTask;
		}

		int block = Owner.Creature.Block;
		if (block >= MinimumBlock)
		{
			return Task.CompletedTask;
		}

		Flash([Owner.Creature]);
		// “修改至16点”按直接补足到 16 处理（不走会再被格挡加成修正的 GainBlock）。
		Owner.Creature.GainBlockInternal(MinimumBlock - block);
		return Task.CompletedTask;
	}
}
