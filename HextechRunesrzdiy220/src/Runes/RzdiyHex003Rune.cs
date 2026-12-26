namespace HextechRunesrzdiy220;

/// <summary>「最佳队友」（猎人，联机）：获得格挡时，我方所有成员（包括奥斯提等宠物）获得 1 点临时敏捷和 1 点临时荆棘。</summary>
public sealed class RzdiyHex003Rune : PackHexRune, IMultiplayerOnlyHex
{
	// 给予能力的过程中如果又获得格挡，不再触发一轮。
	private static readonly HextechScopedDepthGuard ApplyGuard = new();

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

		List<Creature> allies = combatState.Allies
			.Where(static ally => ally.IsAlive)
			.OrderBy(static ally => ally.Player?.NetId ?? 0UL)
			.ThenBy(static ally => ally.CombatId ?? uint.MaxValue)
			.ToList();
		await ApplyGuard.RunAsync(async () =>
		{
			Flash(allies);
			foreach (Creature ally in allies)
			{
				await PowerCmd.Apply<RzdiyHex003TemporaryDexterityPower>(ally, 1m, Owner.Creature, cardSource);
				await PowerCmd.Apply<RzdiyHex003TemporaryThornsPower>(ally, 1m, Owner.Creature, cardSource);
			}
		});
	}
}
