namespace HextechRunesrzdiy180;

/// <summary>+2药水栏位，填充1药水 每场战斗开始时，依次触发你拥有药水50%的效果</summary>
public sealed partial class RzdiyHex109Rune : RzdiyHexBatchRune
{
	private bool _triggeredThisCombat;

	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		await PlayerCmd.GainMaxPotionCount(2, Owner);
		if (!Owner.HasOpenPotionSlots)
		{
			return;
		}

		List<PotionModel> options = HextechGameApiCompat.GetPotionOptions(Owner).ToList();
		if (options.Count == 0)
		{
			return;
		}

		PotionModel canonical = HextechStableRandom.Pick(
			options,
			(RunState)Owner.RunState,
			HextechStableRandom.PotionKey,
			"rdiy-109-fill",
			HextechStableRandom.PlayerKey(Owner));
		await PotionCmd.TryToProcure(canonical.ToMutable(), Owner);
		Flash();
	}

	public override Task BeforeCombatStart()
	{
		_triggeredThisCombat = false;
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_triggeredThisCombat = false;
		return Task.CompletedTask;
	}

	public override async Task AfterPlayerTurnStartEarly(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner
			|| Owner.Creature.IsDead
			|| _triggeredThisCombat
			|| Owner.PlayerCombatState == null
			|| Owner.PlayerCombatState.TurnNumber != 1
			|| Owner.Creature.CombatState is not { } combatState)
		{
			return;
		}

		_triggeredThisCombat = true;
		foreach (PotionModel potion in Owner.Potions.ToList())
		{
			await TryTriggerPotionAtHalfPower(choiceContext, combatState, potion);
		}
	}

	// 原版没有"不消耗药水、按 50% 数值结算一次效果"的公开入口：这里把该药水的所有 DynamicVar 数值临时减半后
	// 反射调用受保护的 OnUse，并在 finally 原样还原（伤害、格挡、治疗百分比、药水能力层数、抽牌等全部走同一张表）。
	// 没有数值可分的二元效果（如选牌/改费/复制下一张）按整次效果触发；异常只记录并跳过，不影响其余药水。
	private async Task TryTriggerPotionAtHalfPower(PlayerChoiceContext choiceContext, HextechCombatState combatState, PotionModel potion)
	{
		if (potion.Usage is PotionUsage.Automatic or PotionUsage.None)
		{
			return;
		}

		Creature? target = ChoosePotionTarget(potion, combatState);
		if (potion.TargetType.IsSingleTarget() && target == null)
		{
			return;
		}

		MethodInfo? onUse = potion.GetType().GetMethod("OnUse", BindingFlags.Instance | BindingFlags.NonPublic);
		if (onUse == null)
		{
			return;
		}

		List<(DynamicVar Var, decimal Value)> originals = [];
		try
		{
			foreach (DynamicVar dynamicVar in potion.DynamicVars.Values)
			{
				originals.Add((dynamicVar, dynamicVar.BaseValue));
				dynamicVar.BaseValue = Math.Floor(dynamicVar.BaseValue * 0.5m);
			}

			if (onUse.Invoke(potion, [choiceContext, target]) is Task task)
			{
				await task;
			}

			Flash();
		}
		catch (Exception ex)
		{
			PackLog.Warn("Rzdiy109", $"Potion half-effect skipped for {potion.Id.Entry}: {ex.GetType().Name}: {ex.Message}");
		}
		finally
		{
			foreach ((DynamicVar dynamicVar, decimal value) in originals)
			{
				dynamicVar.BaseValue = value;
			}
		}
	}

	private Creature? ChoosePotionTarget(PotionModel potion, HextechCombatState combatState)
	{
		return potion.TargetType switch
		{
			TargetType.Self => Owner.Creature,
			TargetType.AnyPlayer => Owner.Creature,
			TargetType.AnyEnemy => combatState.HittableEnemies.FirstOrDefault(static c => c.IsAlive),
			TargetType.AnyAlly => combatState.Players
				.Select(static p => p.Creature)
				.FirstOrDefault(c => c != Owner.Creature && c.IsAlive),
			_ => null
		};
	}
}
