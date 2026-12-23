namespace HextechRunes;

/// <summary>
/// 神圣共鸣（通用，黄金，仅联机）：你恢复生命值或增加最大生命上限时，每名存活队友获得同等的恢复 / 最大生命提升。
/// 治疗取 AfterCurrentHpChanged(delta &gt; 0)：仅在战斗内（有 CombatState）触发，按 hook 给出的 delta 等量治疗队友。
/// 最大生命上限增加走 CreatureCmd.GainMaxHp 的 Harmony 包装：原方法结束后按实际 MaxHp 增量给队友 GainMaxHp；
/// 它在内部触发的 Heal 通过 GainMaxHpDepth 抑制，避免同一份增量被治疗共享重复结算。
/// </summary>
public sealed class DivineResonanceRune : HextechRelicBase
{
	private static readonly HextechScopedDepthGuard ShareGuard = new();
	private static readonly AsyncLocal<int> GainMaxHpDepth = new();

	public override bool IsAvailableForPlayer(Player player)
	{
		return IsNetworkMultiplayer();
	}

	public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
	{
		if (ShareGuard.IsActive
			|| GainMaxHpDepth.Value > 0
			|| delta <= 0m
			|| creature != Owner.Creature
			|| Owner.Creature.IsDead)
		{
			return;
		}

		List<Creature> teammates = GetAliveTeammates(Owner);
		if (teammates.Count == 0)
		{
			return;
		}

		HextechLog.Info("RzdiyDivineResonance", $"heal share: source={Owner.NetId} amount={delta} targets={teammates.Count}.");
		await ShareGuard.RunAsync(async () =>
		{
			Flash();
			foreach (Creature teammate in teammates)
			{
				if (teammate == null || teammate.IsDead)
				{
					continue;
				}

				try
				{
					await CreatureCmd.Heal(teammate, delta);
				}
				catch (Exception ex)
				{
					// 单个目标失败不中断其它队友；记日志定位是否单端异常导致分叉。
					HextechLog.Warn("RzdiyDivineResonance", $"heal share failed: source={Owner.NetId} target={teammate.CombatId} amount={delta} error={ex.GetType().Name}: {ex.Message}");
				}
			}
		});
	}

	internal static List<Creature> GetAliveTeammates(Player owner)
	{
		return owner.RunState.Players
			.Where(static player => player.Creature != null && !player.Creature.IsDead)
			.Where(player => player != owner)
			.OrderBy(static player => player.NetId)
			.Select(static player => player.Creature)
			.ToList();
	}

	internal static async Task ShareMaxHpGain(Creature creature, int delta)
	{
		if (delta <= 0
			|| ShareGuard.IsActive
			|| creature.Player is not Player player
			|| player.GetRelic<DivineResonanceRune>() is not DivineResonanceRune rune
			|| rune.Owner != player
			|| player.Creature.IsDead)
		{
			return;
		}

		List<Creature> teammates = GetAliveTeammates(player);
		if (teammates.Count == 0)
		{
			return;
		}

		HextechLog.Info("RzdiyDivineResonance", $"maxhp share: source={player.NetId} amount={delta} targets={teammates.Count}.");
		await ShareGuard.RunAsync(async () =>
		{
			rune.Flash();
			foreach (Creature teammate in teammates)
			{
				if (teammate == null || teammate.IsDead)
				{
					continue;
				}

				try
				{
					await CreatureCmd.GainMaxHp(teammate, delta);
				}
				catch (Exception ex)
				{
					HextechLog.Warn("RzdiyDivineResonance", $"maxhp share failed: source={player.NetId} target={teammate.CombatId} amount={delta} error={ex.GetType().Name}: {ex.Message}");
				}
			}
		});
	}

	// Prefix 里 GainMaxHpDepth++ 属于调用方执行流；进入异步方法后立刻还原调用方计数，避免状态泄漏，
	// 捕获的异步执行流继续保留 count=1，直到原方法结束（与 HextechCombatHooks.MaxHp 的写法同型）。
	internal static Task WrapGainMaxHp(Task original, Creature creature, int maxHpBefore)
	{
		Task wrapped = CompleteGainMaxHp(original, creature, maxHpBefore);
		GainMaxHpDepth.Value = Math.Max(0, GainMaxHpDepth.Value - 1);
		return wrapped;
	}

	private static async Task CompleteGainMaxHp(Task original, Creature creature, int maxHpBefore)
	{
		try
		{
			await original;
		}
		finally
		{
			GainMaxHpDepth.Value = Math.Max(0, GainMaxHpDepth.Value - 1);
		}

		await ShareMaxHpGain(creature, creature.MaxHp - maxHpBefore);
	}

	[HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.GainMaxHp), typeof(Creature), typeof(decimal))]
	[HextechPatch("rune.divine-resonance.gain-max-hp", "神圣共鸣", Rune = typeof(DivineResonanceRune))]
	private static class GainMaxHpPatch
	{
		private readonly record struct GainState(int MaxHpBefore, bool Tracked);

		// Prefix 用 High：先于 base combat.gain-max-hp 的 Low 前缀（后者会按最大生命系数改写 amount）。
		// 我们只记 MaxHpBefore 并开 GainMaxHpDepth 窗口，具体数值由后续前缀/原版结算，最终以实际 MaxHp 差为准。
		[HarmonyPrefix]
		[HarmonyPriority(Priority.High)]
		private static void Prefix(Creature creature, out GainState __state)
		{
			bool tracked = creature.Player?.GetRelic<DivineResonanceRune>() != null;
			__state = new GainState(creature.MaxHp, tracked);
			if (tracked)
			{
				GainMaxHpDepth.Value++;
			}
		}

		// Harmony: 高优先级先跑，低优先级后跑。base HextechCombatHooks 的 combat.gain-max-hp postfix 是 400，
		// 这里用 Priority.Low 让它先包一层（GoliathMaxHpGuard 在它的 wrapper 里退出），我们再包最外层：
		// 等原 GainMaxHp 的 Goliath 换算和 task 全结束后才 ShareMaxHpGain。若默认 400 与 base 同级，顺序
		// 取决于安装顺序，可能在我们的 ShareMaxHpGain 里仍带着 GoliathMaxHpGuard -> 队友的 GainMaxHp 不换算=不同步。
		[HarmonyPostfix]
		[HarmonyPriority(Priority.Low)]
		private static void Postfix(Creature creature, GainState __state, ref Task __result)
		{
			if (__state.Tracked)
			{
				__result = WrapGainMaxHp(__result, creature, __state.MaxHpBefore);
			}
		}

		[HarmonyFinalizer]
		private static void Finalizer(GainState __state, Exception? __exception)
		{
			// 原方法同步抛异常时 Postfix 不会执行，Prefix 里 GainMaxHpDepth++ 会泄漏；只在异常时补退。
			// 正常/异步异常路径已由 WrapGainMaxHp/Wrap... finally 退掉，不能再减。
			if (__exception != null && __state.Tracked)
			{
				GainMaxHpDepth.Value = Math.Max(0, GainMaxHpDepth.Value - 1);
			}
		}
	}
}
