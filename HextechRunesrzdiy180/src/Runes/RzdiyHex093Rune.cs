namespace HextechRunesrzdiy180;

/// <summary>当你击杀敌人并且没有伤害溢出时，随机获得一个海克斯符文</summary>
public sealed partial class RzdiyHex093Rune : RzdiyHexBatchRune
{
	private int _pendingKillRewards;

	// Doom 秒杀走 AfterDiedToDoom，不产生 DamageResult。用它按 CombatId 去重；每场战斗开始/结束清空。
	private readonly HashSet<uint> _rewardedDoomKillIds = [];

	// 2026-12-21 round114：只有 DoomKill Prefix 时 Doom.Amount == Creature.CurrentHp 的「灾厄值==剩余生命」才算无溢出；
	// AfterDiedToDoom 时 HP 已为 0、DoomPower 已被移除，所以必须在 DoomPower.DoomKill 入口记录精确匹配的 CombatId。
	private static readonly HashSet<uint> DoomExactPreKillCombatIds = [];

	// 2026-12-22 round131：Doom 击杀后 AfterDiedToDoom 时 Power 已被移除（MinionPower 也是），必须在 DoomKill Prefix 预先记录非爪牙。
	private static readonly HashSet<uint> DoomNonMinionPreKillCombatIds = [];

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedPendingKillRewards
	{
		get => _pendingKillRewards;
		set => _pendingKillRewards = Math.Max(0, value);
	}

	protected override bool IsRoleAllowed(Player player) => true;

	public override Task BeforeCombatStart()
	{
		_rewardedDoomKillIds.Clear();
		DoomExactPreKillCombatIds.Clear();
		DoomNonMinionPreKillCombatIds.Clear();
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_rewardedDoomKillIds.Clear();
		DoomExactPreKillCombatIds.Clear();
		DoomNonMinionPreKillCombatIds.Clear();
		return Task.CompletedTask;
	}

	public override Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
	{
		if (Owner.Creature.IsDead
			|| target.Side != CombatSide.Enemy
			|| !result.WasTargetKilled
			|| result.OverkillDamage > 0
			|| !IsNonMinionEnemy(target)
			|| target.IsAlive
			|| (!IsDamageFromOwner(dealer, cardSource)
				&& !IsOwnerOrOwnPet(dealer)
				&& !IsOwnerDamageOverTimeKill(dealer, props, target, cardSource)))
		{
			return Task.CompletedTask;
		}

		Flash([target]);

		// 2026-12-22 round119：所有满足条件的击杀都先挂起，统一到 AfterCombatVictory 再发。
		// AfterDamageGiven 此时还在 CreatureCmd.Damage 的伤害结算里，后面才走 Kill/AfterDeath；
		// 多怪时立刻 RelicCmd.Obtain 会让 AfterObtained 在战斗未收尾时执行：AddCardCopiesToDeckOrHand
		// 会把「获得一张牌」当成临时战斗牌加入手牌（战后消失），附魔/变化只落到牌组副本，
		// 奖励界面/选牌也可能被打断。最后一击的旧 IsEnding 早退问题也在同一时点解决。
		// AfterCombatVictory 时 IsInProgress=false、PlayerCombatState 已收尾：获得牌/删牌/变化/附魔/
		// 奖励界面全部走正常战后上下文；累计 _pendingKillRewards 统一发，不会漏也不会重复。
		_pendingKillRewards++;
		return Task.CompletedTask;
	}

	// 毒/灼烧/下回合伤害等都有 dealer:null、cardSource:null、ValueProp.Unpowered 的相同形状；不能凭
	// 「目标身上有哪个 Power」OR 判定（毒与灼烧同时存在、或 HextechNextTurnDamagePower 的伤害会被误算）。
	// 灼烧用官方 HextechBurnPower.IsResolvingDamage（internal，反射取静态属性）；中毒用下面 PoisonPower.Trigger
	// 的前缀计数；其它无源 Unpowered 伤害一律不算。归属用 IsOwnerPowerSource（持有者给予过即可）。
	private bool IsOwnerDamageOverTimeKill(Creature? dealer, ValueProp props, Creature target, CardModel? cardSource)
	{
		if (dealer != null || cardSource != null || !props.HasFlag(ValueProp.Unpowered))
		{
			return false;
		}

		if (IsHextechBurnDamageResolving())
		{
			return IsOwnerPowerSource<HextechBurnPower>(target);
		}

		if (PoisonTriggerDepth.Value > 0)
		{
			return IsOwnerPowerSource<PoisonPower>(target);
		}

		return false;
	}

	private static readonly PropertyInfo? HextechBurnResolvingProperty = typeof(HextechBurnPower)
		.GetProperty("IsResolvingDamage", BindingFlags.Static | BindingFlags.NonPublic);

	private static bool IsHextechBurnDamageResolving()
	{
		return HextechBurnResolvingProperty?.GetValue(null) is true;
	}

	// 2026-12-21 round117：记录「当前正在 PoisonPower.Trigger 的伤害结算」。只给毒的一个 tick 期间 +1，
	// 正好覆盖 AfterDamageGiven；避免按 target 身上有没有 PoisonPower 乱认。
	private static readonly System.Threading.AsyncLocal<int> PoisonTriggerDepth = new();

	[HarmonyPatch(typeof(PoisonPower), nameof(PoisonPower.Trigger))]
	[PackPatch("rzdiy-hex093.poison-kill-source", "弑神者", Hexes = [typeof(RzdiyHex093Rune)])]
	private static class PoisonTriggerSourcePatch
	{
		[HarmonyPrefix]
		private static void Prefix()
		{
			PoisonTriggerDepth.Value++;
		}

		[HarmonyPostfix]
		private static void Postfix(ref Task __result)
		{
			__result = TrackPoisonAsync(__result);
		}

		private static async Task TrackPoisonAsync(Task original)
		{
			try
			{
				await original;
			}
			finally
			{
				PoisonTriggerDepth.Value--;
			}
		}
	}

	// 2026-12-21 round117（用户口径）：只要持有者玩家「给予过」这个效果（至少一条正向 PowerReceived
	// 记录的 Applier 属于持有者本人/宠物），该毒/灼烧/灾厄刚好击杀就生效；不要求 100% 独占，
	// 队友后来再叠也不抹掉持有者的贡献；若本场没有一条是持有者给的，则不生效。来源类型不筛：
	// 遗物/海克斯/锻造器等只要 Applier 归属持有者都算。无正向记录时回退现有 Power.Applier。
	private bool IsOwnerPowerSource<T>(Creature target) where T : PowerModel
	{
		bool sawAny = false;
		foreach (PowerReceivedEntry entry in CombatManager.Instance.History.Entries.OfType<PowerReceivedEntry>())
		{
			if (entry.Actor != target || entry.Amount <= 0m || entry.Power is not T)
			{
				continue;
			}

			sawAny = true;
			if (IsOwnerOrOwnPet(entry.Applier))
			{
				return true;
			}
		}

		if (sawAny)
		{
			return false;
		}

		return target.GetPower<T>()?.Applier is { } applier && IsOwnerOrOwnPet(applier);
	}

	// 对象引用相等优先；多人下跨客户端 Player 对象可能不是同一个实例，再按 Player.NetId 比。
	// 只认持有者的玩家召唤物/宠物，其它队友的 Creature 不算。
	private bool IsOwnerOrOwnPet(Creature? applier)
	{
		if (applier == null)
		{
			return false;
		}

		if (applier == Owner.Creature || applier.PetOwner == Owner)
		{
			return true;
		}

		Player? applierPlayer = applier.Player ?? applier.PetOwner;
		return applierPlayer != null && applierPlayer.NetId == Owner.NetId;
	}

	// 2026-12-22 round131：官方 Fatal 同款「非爪牙敌人」判定——Powers.All(ShouldOwnerDeathTriggerFatal())。
	// MinionPower / IllusionPower 的爪牙、ReattachPower 等返回 false；普通敌人（含无 power）为 true。
	private static bool IsNonMinionEnemy(Creature target)
		=> target.Side == CombatSide.Enemy && target.Powers.All(static power => power.ShouldOwnerDeathTriggerFatal());

	// DoomPower.DoomKill 走 CreatureCmd.Kill，不产生 DamageResult / AfterDamageGiven。
	// 在 AfterDiedToDoom 统一补记「你施加的灾厄」秒杀：只有 DoomKill 入口 Doom.Amount == CurrentHp 才算无溢出。
	public override Task AfterDiedToDoom(PlayerChoiceContext choiceContext, IReadOnlyList<Creature> creatures)
	{
		if (Owner.Creature.IsDead)
		{
			return Task.CompletedTask;
		}

		List<Creature> qualifying = [];
		foreach (Creature creature in creatures)
		{
			if (creature.CombatId is not uint combatId)
			{
				continue;
			}

			// 每个进入 AfterDiedToDoom 的 CombatId 都消费掉精确匹配标记；只认 DoomKill Prefix 时
			// Doom.Amount == CurrentHp 的灾厄秒杀，Doom 层数高于剩余生命（溢出）一律不算。
			bool exactDoom = DoomExactPreKillCombatIds.Remove(combatId);
			bool nonMinion = DoomNonMinionPreKillCombatIds.Remove(combatId);
			if (creature.Side != CombatSide.Enemy
				|| creature.IsAlive
				|| !exactDoom
				|| !nonMinion
				|| !_rewardedDoomKillIds.Add(combatId)
				|| !IsOwnerPowerSource<DoomPower>(creature))
			{
				continue;
			}

			qualifying.Add(creature);
		}

		if (qualifying.Count == 0)
		{
			return Task.CompletedTask;
		}

		Flash(qualifying);
		// round119：Doom 秒杀同样挂起到 AfterCombatVictory；多怪中段不立刻跑 AfterObtained。
		_pendingKillRewards += qualifying.Count;
		return Task.CompletedTask;
	}
	public override async Task AfterCombatVictory(CombatRoom room)
	{
		if (_pendingKillRewards <= 0 || Owner.Creature.IsDead)
		{
			return;
		}

		int count = _pendingKillRewards;
		_pendingKillRewards = 0;
		await GrantKillRewardsAsync(count, "rzdiy-hex093-kill-deferred");
	}

	private async Task GrantKillRewardsAsync(int count, string context)
	{
		List<Type> candidates = RzdiyHexCrossCharacterSupport.GetAllConfigurableTypes();
		if (candidates.Count == 0)
		{
			return;
		}

		await RzdiyHexCrossCharacterSupport.ObtainRandomRunes(Owner, candidates, count, context);
	}
	// 2026-12-21 round114：DoomPower.DoomKill 入口保存「灾厄值 == 当前生命」的 CombatId；AfterDiedToDoom 时
	// CurrentHp 已成 0、DoomPower 已被移除，靠这个精确匹配判断无溢出。HarmonyPatch 由 ModEntry 自动发现。
	[HarmonyPatch(typeof(DoomPower), nameof(DoomPower.DoomKill))]
	[PackPatch("rzdiy-hex093.doom-exact-kill", "弑神者", Hexes = [typeof(RzdiyHex093Rune)])]
	private static class DoomExactKillPatch
	{
		[HarmonyPrefix]
		private static void Prefix(IReadOnlyList<Creature> creatures)
		{
			foreach (Creature creature in creatures)
			{
				if (creature.CombatId is not uint combatId)
				{
					continue;
				}

				if (IsNonMinionEnemy(creature))
				{
					DoomNonMinionPreKillCombatIds.Add(combatId);
				}
				else
				{
					DoomNonMinionPreKillCombatIds.Remove(combatId);
				}

				DoomPower? doom = creature.GetPower<DoomPower>();
				if (!creature.IsDead && doom != null && doom.Amount == creature.CurrentHp)
				{
					DoomExactPreKillCombatIds.Add(combatId);
				}
				else
				{
					DoomExactPreKillCombatIds.Remove(combatId);
				}
			}
		}
	}

}
