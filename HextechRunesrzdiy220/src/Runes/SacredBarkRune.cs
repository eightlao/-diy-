namespace HextechRunesrzdiy220;

/// <summary>「神圣树皮」（通用）：你使用的药水造成的伤害、给予的格挡、能力层数、能量、治疗和最大生命翻倍。</summary>
/// <remarks>
/// 原版没有药水效果倍率的 Hook，因此在各个数值入口判断“当前是不是某位持有者的药水正在生效”。
/// 抽牌、选牌、改费等不经过这些入口的效果不受影响。
/// </remarks>
public sealed class SacredBarkRune : PackHexRune
{
	// 当前执行流所在的那次药水使用。跟随执行流，因此药水等待选牌时其他玩家的行动不受影响，
	// 使用者中途死亡或效果抛出异常时也会随那次使用一起结束。
	private static readonly AsyncLocal<PotionUse?> CurrentUse = new();

	// 本次药水已翻倍的临时能力会再施加一层真正生效的能力（如临时力量施加力量），那一层不能再翻倍。
	private HashSet<ModelId> _appliedByTemporaryPowers = [];

	protected override void AfterCloned()
	{
		base.AfterCloned();
		_appliedByTemporaryPowers = [];
	}

	private bool IsOwnPotionResolving => CurrentUse.Value is { IsResolving: true } use && use.User == Owner;

	public override Task BeforePotionUsed(PotionModel potion, Creature? target)
	{
		// 死亡时自动使用的瓶中精灵不翻倍。
		if (potion.Owner == Owner && !Owner.Creature.IsDead && CurrentUse.Value is { } use)
		{
			_appliedByTemporaryPowers = [];
			use.IsResolving = true;
			potion.ExecutionFinished += Finish;

			// 原版在药水生效之后、通知其他模型“使用了药水”之前触发这个事件，因此其他遗物的响应不翻倍。
			void Finish(AbstractModel model)
			{
				potion.ExecutionFinished -= Finish;
				use.IsResolving = false;
			}
		}

		return Task.CompletedTask;
	}

	public override Task BeforePowerAmountChanged(PowerModel power, decimal amount, Creature target, Creature? applier, CardModel? cardSource)
	{
		if (power is ITemporaryPower temporary && IsOwnPotionResolving)
		{
			_appliedByTemporaryPowers.Add(temporary.InternallyAppliedPower.Id);
		}

		return Task.CompletedTask;
	}

	public override decimal ModifyDamageMultiplicativeCompat(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		return amount > 0m && cardSource == null && dealer == Owner.Creature && IsOwnPotionResolving ? 2m : 1m;
	}

	public override decimal ModifyBlockMultiplicative(Creature target, decimal block, ValueProp props, CardModel? cardSource, CardPlay? cardPlay)
	{
		return block > 0m && IsOwnPotionResolving ? 2m : 1m;
	}

	// 集中药水、复制药水以喝下它的玩家为施加者，所以不能只认持有者自己。
	public override decimal ModifyPowerAmountGivenMultiplicative(PowerModel power, Creature giver, decimal amount, Creature? target, CardModel? cardSource)
	{
		return amount > 0m
			&& cardSource == null
			&& giver.IsPlayer
			&& IsOwnPotionResolving
			&& !_appliedByTemporaryPowers.Contains(power.Id)
				? 2m
				: 1m;
	}

	public override decimal ModifyEnergyGain(Player player, decimal amount)
	{
		return amount > 0m && IsOwnPotionResolving ? amount * 2m : amount;
	}

	/// <summary>翻倍后在这次命令内部停用：增加最大生命会接着治疗同样的数值，那次治疗已经包含翻倍。</summary>
	private static PotionUse? DoubleAndSuspend(ref decimal amount)
	{
		if (amount <= 0m || CurrentUse.Value is not { IsResolving: true } use)
		{
			return null;
		}

		amount *= 2m;
		CurrentUse.Value = null;
		return use;
	}

	private static void Resume(PotionUse? suspended)
	{
		if (suspended != null)
		{
			CurrentUse.Value = suspended;
		}
	}

	/// <summary>一次药水使用。只有使用者持有本海克斯时才会进入 <see cref="IsResolving"/>。</summary>
	private sealed class PotionUse(Player user)
	{
		internal Player User { get; } = user;

		internal bool IsResolving { get; set; }
	}

	/// <summary>给每次药水使用划定执行流。</summary>
	/// <remarks>模型自己的 BeforePotionUsed 是异步 Hook，在里面写入的执行流标记传不回药水的使用流程，只能在流程开始前写好、返回后还原。</remarks>
	[HarmonyPatch(typeof(PotionModel), nameof(PotionModel.OnUseWrapper))]
	[PackPatch("rune.sacred-bark.potion-use", "神圣树皮", Hexes = [typeof(SacredBarkRune)])]
	private static class PotionUsePatch
	{
		[HarmonyPrefix]
		private static void Prefix(PotionModel __instance, out PotionUse? __state)
		{
			__state = CurrentUse.Value;
			CurrentUse.Value = new PotionUse(__instance.Owner);
		}

		[HarmonyFinalizer]
		private static void Finalizer(PotionUse? __state)
		{
			CurrentUse.Value = __state;
		}
	}

	// 以下两个前缀用默认优先级，先于本体 Low 优先级的治疗倍率、治疗封顶和最大生命系数。
	[HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.Heal), typeof(Creature), typeof(decimal), typeof(bool))]
	[PackPatch("rune.sacred-bark.potion-heal", "神圣树皮", Hexes = [typeof(SacredBarkRune)])]
	private static class PotionHealPatch
	{
		[HarmonyPrefix]
		private static void Prefix(ref decimal amount, out PotionUse? __state)
		{
			__state = DoubleAndSuspend(ref amount);
		}

		[HarmonyFinalizer]
		private static void Finalizer(PotionUse? __state)
		{
			Resume(__state);
		}
	}

	[HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.GainMaxHp), typeof(Creature), typeof(decimal))]
	[PackPatch("rune.sacred-bark.potion-max-hp", "神圣树皮", Hexes = [typeof(SacredBarkRune)])]
	private static class PotionMaxHpPatch
	{
		[HarmonyPrefix]
		private static void Prefix(ref decimal amount, out PotionUse? __state)
		{
			__state = DoubleAndSuspend(ref amount);
		}

		[HarmonyFinalizer]
		private static void Finalizer(PotionUse? __state)
		{
			Resume(__state);
		}
	}
}
