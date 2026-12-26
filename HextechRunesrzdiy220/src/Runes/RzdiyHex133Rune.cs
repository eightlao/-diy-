namespace HextechRunesrzdiy220;

/// <summary>「礼炮齐鸣」（通用，联机）：回合结束时对所有单位造成 15 点伤害，再给予存活的所有单位 25 点格挡。</summary>
public sealed class RzdiyHex133Rune : PackHexRune, IMultiplayerOnlyHex
{
	private const decimal DamageToAll = 15m;
	private const decimal BlockToAll = 25m;

	public override async Task AfterTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side != Owner.Creature.Side
			|| Owner.Creature.IsDead
			|| CombatManager.Instance.IsOverOrEnding
			|| Owner.Creature.CombatState is not { } combatState)
		{
			return;
		}

		// 固定次序，使各端逐个结算的先后一致。
		List<Creature> targets = combatState.Creatures
			.Where(static creature => creature.IsAlive)
			.OrderBy(static creature => creature.Side)
			.ThenBy(static creature => creature.Player?.NetId ?? 0UL)
			.ThenBy(static creature => creature.CombatId ?? uint.MaxValue)
			.ToList();
		Flash(targets);
		await HextechGameApiCompat.Damage(choiceContext, targets, DamageToAll, ValueProp.Unpowered, Owner.Creature, null);

		foreach (Creature target in targets)
		{
			if (CombatManager.Instance.IsOverOrEnding)
			{
				return;
			}

			if (target.IsAlive)
			{
				await CreatureCmd.GainBlock(target, BlockToAll, ValueProp.Unpowered, null);
			}
		}
	}
}
