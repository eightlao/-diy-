namespace HextechRunesrzdiy220;

/// <summary>「弑神者」（通用）：你击杀敌人且没有伤害溢出时，随机获得一个海克斯。</summary>
/// <remarks>
/// 奖励先计数，战斗胜利后统一发放：伤害还在结算时发放海克斯，“获得一张牌”会变成只在本场有效的战斗牌，选牌界面也会打断结算。
/// </remarks>
public sealed class RzdiyHex093Rune : PackHexRune
{
	private static readonly HextechScopedDepthGuard PoisonTick = new();

	// 灾厄处决前满足“灾厄层数等于生命、且不是爪牙”的敌人。处决后能力已移除、生命已归零，只能提前记录。
	// 多名持有者共用同一份记录，因此只在下次处决和换场时更新，不在读取时移除。
	private static readonly HashSet<uint> ExactDoomTargets = [];

	// 每次克隆都换新集合，否则多名持有者会共用同一份。
	private HashSet<uint> _rewardedDoomTargets = [];
	private int _pendingRewards;

	protected override void AfterCloned()
	{
		base.AfterCloned();
		_rewardedDoomTargets = [];
	}

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedPendingKillRewards
	{
		get => _pendingRewards;
		set => _pendingRewards = Math.Max(0, value);
	}

	public override Task BeforeCombatStart()
	{
		ResetCombatState();
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		ResetCombatState();
		return Task.CompletedTask;
	}

	public override Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
	{
		if (!Owner.Creature.IsDead
			&& result.WasTargetKilled
			&& result.OverkillDamage <= 0
			&& !target.IsAlive
			&& CountsAsKill(target)
			&& IsOwnerKill(dealer, props, target, cardSource))
		{
			Flash([target]);
			_pendingRewards++;
		}

		return Task.CompletedTask;
	}

	// 灾厄处决不经过伤害结算，不会触发 AfterDamageGiven。
	public override Task AfterDiedToDoom(PlayerChoiceContext choiceContext, IReadOnlyList<Creature> creatures)
	{
		if (Owner.Creature.IsDead)
		{
			return Task.CompletedTask;
		}

		// 「致命」放在处决完成之后判（与原版 BookRepairKnife / DoomPower 的 AfterDiedToDoom 同一时机）：
		// 同生共死的生命链接 / 千足虫的接续这类复活 power 的 ShouldOwnerDeathTriggerFatal 要看「其他敌人是否也死了」——
		// 处决前（Prefix）它们都还活着 → 会漏掉同一批被灾厄处决的致命击杀。
		List<Creature> killed = creatures
			.Where(creature => creature is { IsAlive: false, CombatId: { } combatId }
				&& ExactDoomTargets.Contains(combatId)
				&& !_rewardedDoomTargets.Contains(combatId)
				&& CountsAsKill(creature)
				&& HasAppliedByOwner<DoomPower>(creature))
			.ToList();
		if (killed.Count > 0)
		{
			_rewardedDoomTargets.UnionWith(killed.Select(static creature => creature.CombatId!.Value));
			Flash(killed);
			_pendingRewards += killed.Count;
		}

		return Task.CompletedTask;
	}

	public override async Task AfterCombatVictory(CombatRoom room)
	{
		if (_pendingRewards <= 0 || Owner.Creature.IsDead)
		{
			return;
		}

		int count = _pendingRewards;
		_pendingRewards = 0;
		try
		{
			await CrossCharacterHexes.ObtainRandomAsync(Owner, CrossCharacterHexes.GetAllConfigurable(), count, "rzdiy-hex093-kill-deferred");
		}
		catch (Exception ex)
		{
			// 发奖中途任何异常都不能把 AfterCombatVictory 整个打断——原版此时已经结束战斗但还没走完结算/存档，抛出去会卡死。
			PackLog.Error("RzdiyHex093", $"deferred reward grant failed: count={count} error={ex.GetType().Name}: {ex.Message}");
		}
	}

	private void ResetCombatState()
	{
		_rewardedDoomTargets.Clear();
		ExactDoomTargets.Clear();
	}

	// 与原版“致命”同口径：爪牙不算。
	private static bool CountsAsKill(Creature target)
	{
		return target.Side == CombatSide.Enemy && target.Powers.All(static power => power.ShouldOwnerDeathTriggerFatal());
	}

	private bool IsOwnerKill(Creature? dealer, ValueProp props, Creature target, CardModel? cardSource)
	{
		if (IsDamageFromOwner(dealer, cardSource))
		{
			return true;
		}

		// 中毒和灼烧的伤害没有来源，形状与其他无来源伤害相同，靠“正在结算哪一种”区分。
		if (dealer != null || cardSource != null || !props.HasFlag(ValueProp.Unpowered))
		{
			return false;
		}

		return HextechInternals.IsResolvingBurnDamage
			? HasAppliedByOwner<HextechBurnPower>(target)
			: PoisonTick.IsActive && HasAppliedByOwner<PoisonPower>(target);
	}

	/// <summary>持有者或其宠物是否给目标施加过该能力。多人叠加时，只要有一份来自持有者就算。</summary>
	private bool HasAppliedByOwner<TPower>(Creature target) where TPower : PowerModel
	{
		List<PowerReceivedEntry> applications = CombatManager.Instance.History.Entries
			.OfType<PowerReceivedEntry>()
			.Where(entry => entry.Actor == target && entry.Amount > 0m && entry.Power is TPower)
			.ToList();
		return applications.Count > 0
			? applications.Any(entry => IsOwnerOrPet(entry.Applier))
			: IsOwnerOrPet(target.GetPower<TPower>()?.Applier);
	}

	/// <summary>标记中毒的一次结算，供无来源伤害判断是不是中毒造成的。</summary>
	[HarmonyPatch(typeof(PoisonPower), nameof(PoisonPower.Trigger))]
	[PackPatch("rune.rzdiy-093.poison-source", "弑神者", Hexes = [typeof(RzdiyHex093Rune)])]
	private static class PoisonTickPatch
	{
		[HarmonyPrefix]
		private static void Prefix()
		{
			PoisonTick.Enter();
		}

		[HarmonyPostfix]
		private static void Postfix(ref Task __result)
		{
			__result = PoisonTick.WrapEnteredTask(__result);
		}
	}

	/// <summary>在灾厄处决之前记录哪些敌人没有溢出（致命的判定挪到 AfterDiedToDoom 里做）。</summary>
	[HarmonyPatch(typeof(DoomPower), nameof(DoomPower.DoomKill))]
	[PackPatch("rune.rzdiy-093.doom-exact-kill", "弑神者", Hexes = [typeof(RzdiyHex093Rune)])]
	private static class DoomKillPatch
	{
		[HarmonyPrefix]
		private static void Prefix(IReadOnlyList<Creature> creatures)
		{
			foreach (Creature creature in creatures)
			{
				if (creature.CombatId is not { } combatId)
				{
					continue;
				}

				// 只看「灾厄层数恰好等于当前生命」的未溢出；CountsAsKill 交到 AfterDiedToDoom（所有目标都已死后）再判。
				if (!creature.IsDead && creature.GetPower<DoomPower>()?.Amount == creature.CurrentHp)
				{
					ExactDoomTargets.Add(combatId);
				}
				else
				{
					ExactDoomTargets.Remove(combatId);
				}
			}
		}
	}
}
