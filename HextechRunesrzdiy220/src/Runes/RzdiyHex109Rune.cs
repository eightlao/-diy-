namespace HextechRunesrzdiy220;

/// <summary>「备用药剂」（通用）：拾起时，获得 2 个药水栏位和 1 瓶随机药水；每场战斗开始时，依次触发你拥有的药水 50% 的效果，不消耗药水。</summary>
/// <remarks>选牌、改耗能这类没有数值的效果无法减半，按完整效果触发；只能自动触发或不能使用的药水跳过。</remarks>
public sealed class RzdiyHex109Rune : PackHexRune
{
	private const int PotionSlots = 2;
	private const decimal EffectRatio = 0.5m;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		await PlayerCmd.GainMaxPotionCount(PotionSlots, Owner);
		List<PotionModel> options = HextechGameApiCompat.GetPotionOptions(Owner).ToList();
		if (!Owner.HasOpenPotionSlots || options.Count == 0)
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

	public override async Task AfterPlayerTurnStartEarly(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner || !IsOwnersFirstTurn)
		{
			return;
		}

		foreach (PotionModel potion in Owner.Potions.ToList())
		{
			if (Owner.Creature.IsDead || Owner.Creature.CombatState is not { } combatState)
			{
				return;
			}

			Creature? target = PickTarget(potion, combatState);
			if (potion.Usage is PotionUsage.Automatic or PotionUsage.None || (target == null && potion.TargetType.IsSingleTarget()))
			{
				continue;
			}

			await TriggerAtReducedPowerAsync(choiceContext, potion, target);
		}
	}

	private Creature? PickTarget(PotionModel potion, HextechCombatState combatState)
	{
		return potion.TargetType switch
		{
			TargetType.Self or TargetType.AnyPlayer => Owner.Creature,
			TargetType.AnyEnemy => combatState.HittableEnemies.FirstOrDefault(static enemy => enemy.IsAlive),
			TargetType.AnyAlly => combatState.Players
				.Select(static player => player.Creature)
				.FirstOrDefault(creature => creature != Owner.Creature && creature.IsAlive),
			_ => null
		};
	}

	/// <summary>把药水的全部数值临时按 50% 比例缩小（向上取整），直接执行它的使用效果，结束后还原。</summary>
	/// <remarks>原版没有“触发效果但不消耗”的公开入口。对基类的虚方法反射调用会执行各药水自己的实现。</remarks>
	private async Task TriggerAtReducedPowerAsync(PlayerChoiceContext choiceContext, PotionModel potion, Creature? target)
	{
		if (VanillaMembers.PotionOnUse is not { } onUse)
		{
			return;
		}

		List<(DynamicVar Variable, decimal Value)> originals = potion.DynamicVars.Values
			.Select(static variable => (variable, variable.BaseValue))
			.ToList();
		try
		{
			foreach ((DynamicVar variable, decimal value) in originals)
			{
				variable.BaseValue = Math.Ceiling(value * EffectRatio);
			}

			await (Task)onUse.Invoke(potion, [choiceContext, target])!;
			Flash();
		}
		finally
		{
			foreach ((DynamicVar variable, decimal value) in originals)
			{
				variable.BaseValue = value;
			}
		}
	}
}
