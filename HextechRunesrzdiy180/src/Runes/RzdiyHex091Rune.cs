namespace HextechRunesrzdiy180;

/// <summary>「功能饮料」（通用）：你的回合内每获得 1 点能量，抽 1 张牌。</summary>
/// <remarks>
/// 与「纯粹主义者」同时持有时，抽牌变成能量、能量又触发抽牌，会无限循环。
/// 因抽牌而再次获得能量时改为一次性获得 99 点能量，这次不再触发抽牌，循环到此为止。
/// </remarks>
public sealed class RzdiyHex091Rune : PackHexRune
{
	private const decimal LoopEnergy = 99m;

	private HextechScopedDepthGuard _drawing = new();
	private HextechScopedDepthGuard _grantingLoopEnergy = new();

	// 模型按字段浅拷贝，不重建的话所有玩家会共用规范模型上的那一份标记。
	protected override void AfterCloned()
	{
		base.AfterCloned();
		_drawing = new HextechScopedDepthGuard();
		_grantingLoopEnergy = new HextechScopedDepthGuard();
	}

	private async Task DrawAfterGainAsync(Task gainEnergy, int energyBefore)
	{
		await gainEnergy;
		if (Owner.Creature.IsDead || Owner.PlayerCombatState is not { } combatState)
		{
			return;
		}

		int gained = combatState.Energy - energyBefore;
		if (gained <= 0)
		{
			return;
		}

		if (_drawing.IsActive)
		{
			await _grantingLoopEnergy.RunAsync(() => PlayerCmd.GainEnergy(LoopEnergy, Owner));
		}
		else
		{
			await _drawing.RunAsync(() => CardPileCmd.Draw(new BlockingPlayerChoiceContext(), gained, Owner));
		}
	}

	/// <remarks>原版没有“获得能量之后”的 Hook；AfterModifyingEnergyGain 只在有模型改动了能量数值时才调用，而且早于能量到账。</remarks>
	[HarmonyPatch(typeof(PlayerCmd), nameof(PlayerCmd.GainEnergy), typeof(decimal), typeof(Player))]
	[PackPatch("rune.rzdiy-091.energy-draw", "功能饮料", Hexes = [typeof(RzdiyHex091Rune)])]
	private static class EnergyGainDrawPatch
	{
		[HarmonyPrefix]
		private static void Prefix(Player player, out (RzdiyHex091Rune Rune, int EnergyBefore)? __state)
		{
			__state = player.Creature is { IsAlive: true, CombatState.CurrentSide: CombatSide.Player }
				&& player.PlayerCombatState is { } combatState
				&& CombatManager.Instance.IsInProgress
				&& player.GetRelic<RzdiyHex091Rune>() is { } rune
				&& !rune._grantingLoopEnergy.IsActive
					? (rune, combatState.Energy)
					: null;
		}

		[HarmonyPostfix]
		private static void Postfix((RzdiyHex091Rune Rune, int EnergyBefore)? __state, ref Task __result)
		{
			if (__state is { } gain)
			{
				__result = gain.Rune.DrawAfterGainAsync(__result, gain.EnergyBefore);
			}
		}
	}
}
