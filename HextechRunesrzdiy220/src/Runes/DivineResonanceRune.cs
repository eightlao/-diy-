namespace HextechRunesrzdiy220;

/// <summary>「神圣共鸣」（通用，联机）：你在战斗中恢复生命，或增加最大生命时，每名存活队友获得一半（向下取整）的恢复或最大生命。</summary>
public sealed class DivineResonanceRune : PackHexRune, IMultiplayerOnlyHex
{
	// 分享给队友的恢复和最大生命不再触发任何人的神圣共鸣。
	private static readonly HextechScopedDepthGuard Sharing = new();

	// 增加最大生命会附带同样数值的恢复。这部分已随最大生命分享，不再单独分享一次。
	private static readonly HextechScopedDepthGuard GainingMaxHp = new();

	public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
	{
		if (creature == Owner.Creature && delta > 0m && !GainingMaxHp.IsActive)
		{
			// 用户 2026-12-24 的要求：队友只获得“一半的数值”，向下取整（不足 1 点不分享）。
			decimal shared = HalfOf(delta);
			if (shared > 0m)
			{
				await ShareAsync(teammate => CreatureCmd.Heal(teammate, shared));
			}
		}
	}

	private async Task ShareMaxHpGainAsync(int gained)
	{
		int shared = gained / 2;
		if (shared > 0)
		{
			await ShareAsync(teammate => CreatureCmd.GainMaxHp(teammate, shared));
		}
	}

	private static decimal HalfOf(decimal amount) => Math.Floor(amount / 2m);

	private async Task ShareAsync(Func<Creature, Task> share)
	{
		if (Sharing.IsActive || Owner.Creature.IsDead || AutoPlay.GetOtherAlivePlayers(Owner) is not { Count: > 0 } teammates)
		{
			return;
		}

		await Sharing.RunAsync(async () =>
		{
			Flash();
			foreach (Player teammate in teammates.Where(static teammate => teammate.Creature.IsAlive))
			{
				await share(teammate.Creature);
			}
		});
	}

	/// <summary>按最大生命的实际增量分享，本体的最大生命系数已计入。</summary>
	[HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.GainMaxHp), typeof(Creature), typeof(decimal))]
	[PackPatch("rune.divine-resonance.gain-max-hp", "神圣共鸣", Hexes = [typeof(DivineResonanceRune)])]
	private static class GainMaxHpPatch
	{
		[HarmonyPrefix]
		[HarmonyPriority(Priority.High)]
		private static void Prefix(Creature creature, out int? __state)
		{
			__state = null;
			if (!Sharing.IsActive && creature.Player?.GetRelic<DivineResonanceRune>() != null)
			{
				__state = creature.MaxHp;
				GainingMaxHp.Enter();
			}
		}

		// 必须包在本体的后缀外面：本体在自己的包装里退出最大生命换算的作用域，
		// 在那之前分享，队友获得的最大生命就不会按队友自己的系数换算。
		[HarmonyPostfix]
		[HarmonyPriority(Priority.Low)]
		private static void Postfix(Creature creature, ref Task __result, ref int? __state)
		{
			if (__state is { } maxHpBefore && creature.Player?.GetRelic<DivineResonanceRune>() is { } rune)
			{
				__state = null;
				__result = GainingMaxHp.WrapEnteredTask(__result, () => rune.ShareMaxHpGainAsync(creature.MaxHp - maxHpBefore));
			}
		}

		// 同步抛出异常时后缀不会执行，在这里退出前缀进入的作用域。
		[HarmonyFinalizer]
		private static void Finalizer(int? __state)
		{
			if (__state != null)
			{
				GainingMaxHp.Exit();
			}
		}
	}
}
