namespace HextechRunesrzdiy180;

/// <summary>回合开始时所有玩家获得两点敏捷，敌人全体获得一点力量</summary>
public sealed partial class RzdiyHex055Rune : RzdiyHexBatchRune
{
	// 2026-12-23 round156：xlsx C87 归类改为“通用（联机专属）”；单机不进入选池/发放。
	protected override bool IsRoleAllowed(Player player) => IsNetworkMultiplayer();

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner || Owner.Creature.IsDead || Owner.Creature.CombatState is not HextechCombatState combatState)
		{
			return;
		}

		// 2026-12-23 round155：E87 改为“所有玩家获得两点敏捷”（不再只给 Owner）。
		List<Creature> targets = combatState.Players
			.Where(static target => target.Creature != null && target.Creature.IsAlive)
			.OrderBy(static target => target.NetId)
			.Select(static target => target.Creature)
			.ToList();

		Flash();
		foreach (Creature target in targets)
		{
			try
			{
				await PowerCmd.Apply<DexterityPower>(choiceContext, target, 2m, Owner.Creature, null);
			}
			catch (Exception ex)
			{
				PackLog.Warn("RzdiyHex055", $"all-player dexterity apply failed: target={target.CombatId} error={ex.GetType().Name}: {ex.Message}");
			}
		}

		foreach (Creature enemy in combatState.Enemies.Where(static e => !e.IsDead).ToList())
		{
			await PowerCmd.Apply<StrengthPower>(choiceContext, enemy, 1m, Owner.Creature, null);
		}
	}
}
