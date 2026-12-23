namespace HextechRunesrzdiy180;

/// <summary>回合结束时对所有单位造成15点伤害，再给予所有单位25点格挡</summary>
public sealed partial class RzdiyHex133Rune : RzdiyHexBatchRune
{
	private const decimal DamageAmount = 15m;
	private const decimal BlockAmount = 25m;

	protected override bool IsRoleAllowed(Player player) => IsNetworkMultiplayer();

	public override async Task AfterTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side != Owner.Creature.Side || Owner.Creature.IsDead)
		{
			return;
		}

		HextechCombatState? combatState = Owner.Creature.CombatState;
		if (combatState == null || CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}

		// 2026-12-21：描述由“对所有人”改“对所有单位”→目标改为战斗中的全部存活 Creature
		// （所有玩家、敌人、宠物/召唤物如 Osty/GasBomb）。按 Side→NetId→CombatId 固定顺序，
		// 所有客户端对同一目标列表执行同一 group damage/block，保持联机同步。
		List<Creature> targets = combatState.Creatures
			.Where(static creature => creature != null && !creature.IsDead)
			.OrderBy(static creature => creature.Side)
			.ThenBy(static creature => creature.IsPlayer ? creature.Player.NetId : 0UL)
			.ThenBy(static creature => creature.CombatId ?? uint.MaxValue)
			.ToList();
		if (targets.Count == 0)
		{
			return;
		}

		Flash(targets);
		// 对所有单位：伤害可被格挡，先造成伤害再给格挡。
		await HextechGameApiCompat.Damage(choiceContext, targets, DamageAmount, ValueProp.Unpowered, Owner.Creature, null);
		if (CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}

		foreach (Creature unit in targets)
		{
			if (unit == null || unit.IsDead)
			{
				continue;
			}

			try
			{
				await CreatureCmd.GainBlock(unit, BlockAmount, ValueProp.Unpowered, null);
			}
			catch (Exception ex)
			{
				PackLog.Warn("RzdiyHex133", $"all-unit block failed: source={Owner.NetId} target={unit.CombatId} amount={BlockAmount} error={ex.GetType().Name}: {ex.Message}");
			}
		}
	}
}
