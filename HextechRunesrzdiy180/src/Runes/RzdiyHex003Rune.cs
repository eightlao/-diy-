namespace HextechRunesrzdiy180;

/// <summary>每当你获得格挡时，给与所有人（含奥斯提/宠物）1点临时敏捷和1点临时荆棘</summary>
public sealed partial class RzdiyHex003Rune : RzdiyHexBatchRune
{
	// 重入锁改 AsyncLocal：普通 bool 被并发 async 流共享，可能只在一端误抑制合法触发→不同步；
	// HextechScopedDepthGuard 的深度只在当前异步执行流可见，嵌套响应链共享、彼此并发不互相抑制。
	private static readonly HextechScopedDepthGuard ApplyGuard = new();

	protected override bool IsRoleAllowed(Player player) => IsNetworkMultiplayer() && IsSilentPlayer(player);

	public override async Task AfterBlockGained(Creature creature, decimal amount, ValueProp props, CardModel? cardSource)
	{
		if (ApplyGuard.IsActive
			|| creature != Owner.Creature
			|| amount <= 0m
			|| Owner.Creature.IsDead
			|| Owner.Creature.CombatState is not { } combatState)
		{
			return;
		}

		// 2026-12-23 round155：“所有人”包含所有玩家侧生物（含奥斯提等宠物/召唤物），不再只遍历 Players。
		List<Creature> targets = combatState.Allies
			.Where(static target => target != null && target.IsAlive)
			.OrderBy(static target => target.IsPlayer ? target.Player.NetId : 0UL)
			.ThenBy(static target => target.CombatId ?? uint.MaxValue)
			.ToList();
		if (targets.Count == 0)
		{
			return;
		}

		await ApplyGuard.RunAsync(async () =>
		{
			Flash(targets);
			foreach (Creature target in targets)
			{
				try
				{
					await PowerCmd.Apply<RzdiyHex003TemporaryDexterityPower>(target, 1m, Owner.Creature, cardSource);
					await PowerCmd.Apply<RzdiyHex003TemporaryThornsPower>(target, 1m, Owner.Creature, cardSource);
				}
				catch (Exception ex)
				{
					PackLog.Warn("RzdiyHex003", $"all-ally dex/thorns apply failed: source={Owner.NetId} target={target.CombatId} error={ex.GetType().Name}: {ex.Message}");
				}
			}
		});
	}
}
