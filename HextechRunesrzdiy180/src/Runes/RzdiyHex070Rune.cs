namespace HextechRunesrzdiy180;

public sealed partial class RzdiyHex070Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	// “失去生命”按无格挡、无增伤修正的伤害处理（不触发格挡/力量/易伤），只扣20点生命。
	public override async Task BeforeCombatStart()
	{
		if (Owner.Creature.IsDead
			|| Owner.Creature.CombatState is not HextechCombatState combatState
			|| CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}

		List<Creature> enemies = combatState.Enemies.Where(static e => !e.IsDead).ToList();
		if (enemies.Count == 0)
		{
			return;
		}

		Flash();
		await HextechGameApiCompat.Damage(
			new BlockingPlayerChoiceContext(),
			enemies,
			20m,
			ValueProp.Unblockable | ValueProp.Unpowered,
			null,
			null);
	}
}
