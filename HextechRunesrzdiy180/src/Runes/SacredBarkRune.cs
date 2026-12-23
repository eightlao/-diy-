namespace HextechRunesrzdiy180;

/// <summary>
/// 神圣树皮（通用，白银）：你使用的药水效果翻倍。
/// 原版没有通用的“药水效果倍率” Hook，这里在 BeforePotionUsed / AfterPotionUsed 之间记下本轮药水，
/// 再对治疗、最大生命、伤害、格挡、能力层数、能量等通用数值入口做 ×2 的近似实现。
/// 不覆盖改费、选牌、复活等非数值效果。
/// </summary>
public sealed class SacredBarkRune : HextechRelicBase
{
	// BeforePotionUsed 在 OnUse 之前、AfterPotionUsed 在 OnUse 之后；用静态字段跨 hook 标记“当前结算的药水”。
	private static PotionModel? _activePotion;

	private static bool IsPotionEffectActive
	{
		get
		{
			PotionModel? potion = _activePotion;
			return potion != null && potion.Owner.GetRelic<SacredBarkRune>() != null;
		}
	}

	public override Task BeforePotionUsed(PotionModel potion, Creature? target)
	{
		if (potion.Owner == Owner && !Owner.Creature.IsDead)
		{
			_activePotion = potion;
		}

		return Task.CompletedTask;
	}

	public override Task AfterPotionUsed(PotionModel potion, Creature? target)
	{
		if (ReferenceEquals(_activePotion, potion))
		{
			_activePotion = null;
		}

		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_activePotion = null;
		return Task.CompletedTask;
	}

	public override decimal ModifyDamageMultiplicativeCompat(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		// 药水伤害以 Owner.Creature 为 dealer、无 cardSource；只在当前药水结算窗口内翻倍。
		return amount > 0m && cardSource == null && dealer == Owner.Creature && IsPotionEffectActive ? 2m : 1m;
	}

	public override decimal ModifyBlockMultiplicative(Creature target, decimal block, ValueProp props, CardModel? cardSource, CardPlay? cardPlay)
	{
		return block > 0m && IsPotionEffectActive ? 2m : 1m;
	}

	public override decimal ModifyPowerAmountGivenMultiplicative(PowerModel power, Creature giver, decimal amount, Creature? target, CardModel? cardSource)
	{
		return amount > 0m && cardSource == null && giver == Owner.Creature && IsPotionEffectActive ? 2m : 1m;
	}

	public override decimal ModifyEnergyGain(Player player, decimal amount)
	{
		return amount > 0m && player == Owner && IsPotionEffectActive ? amount * 2m : amount;
	}

	internal static void TryDoublePotionHeal(Creature creature, ref decimal amount)
	{
		if (amount > 0m && IsPotionEffectActive)
		{
			amount *= 2m;
		}
	}

	internal static void TryDoublePotionMaxHpGain(Creature creature, ref decimal amount)
	{
		if (amount > 0m && IsPotionEffectActive)
		{
			amount *= 2m;
		}
	}

	// 0.111.0–0.115.0 的 CreatureCmd.Heal 签名一致；优先级 Normal 先于 HextechCombatHooks.HealPatch 的 Priority.Low 前缀，
	// 先翻倍原始数值，再让既有的治疗倍率/封顶前缀按原顺序生效。
	[HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.Heal), typeof(Creature), typeof(decimal), typeof(bool))]
	[PackPatch("rune.sacred-bark.potion-heal", "神圣树皮", Hexes = [typeof(SacredBarkRune)])]
	private static class PotionHealPatch
	{
		[HarmonyPrefix]
		[HarmonyPriority(Priority.Normal)]
		private static void Prefix(Creature creature, ref decimal amount)
		{
			TryDoublePotionHeal(creature, ref amount);
		}
	}

	[HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.GainMaxHp), typeof(Creature), typeof(decimal))]
	[PackPatch("rune.sacred-bark.potion-max-hp", "神圣树皮", Hexes = [typeof(SacredBarkRune)])]
	private static class PotionMaxHpPatch
	{
		[HarmonyPrefix]
		[HarmonyPriority(Priority.Normal)]
		private static void Prefix(Creature creature, ref decimal amount)
		{
			TryDoublePotionMaxHpGain(creature, ref amount);
		}
	}
}
