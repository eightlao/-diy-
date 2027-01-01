using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Entities.CardRewardAlternatives;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;

namespace HextechRunesrzdiy220;

/// <summary>敌方「蛇吞象」：每场战斗敌方首次造成伤害时，给予该玩家其生命上限 4% 的中毒。</summary>
public sealed class RzdiyHex165EnemyRune : EnemyHexDisplayRelic
{
	protected override string IconFileName => "serpentsFangRune.png";
}

public sealed class RzdiyHex165EnemyPower : EnemyHexPower
{
	/// <summary>首次造成伤害时按玩家最大生命值的 4% 施加中毒（向下取整，至少 1 层）。工作簿、11 语与界面 enemyDescription 同口径。</summary>
	internal const decimal PoisonMaxHpPercent = 4m;

	private static readonly ConditionalWeakTable<ICombatState, StrongBox<bool>> Used = new();

	internal static int PoisonStacksFor(int maxHp)
	{
		return Math.Max(1, (int)Math.Floor(maxHp * PoisonMaxHpPercent / 100m));
	}

	public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
	{
		if (dealer is not { Side: CombatSide.Enemy } || target.Side != CombatSide.Player || result.TotalDamage <= 0 || Owner.CombatState is not { } combatState)
		{
			return;
		}

		StrongBox<bool> flag = Used.GetValue(combatState, static _ => new StrongBox<bool>(false));
		if (flag.Value)
		{
			return;
		}

		flag.Value = true;
		int poison = PoisonStacksFor(target.MaxHp);
		await PowerCmd.Apply<PoisonPower>(choiceContext, target, poison, dealer, null);
	}
}

/// <summary>敌方「图像损坏」：卡牌名称、描述与卡面变为乱码。当前版本仅登记，效果待实现。</summary>
public sealed class RzdiyHex166EnemyRune : EnemyHexDisplayRelic
{
	protected override string IconFileName => "corruptedBranchRune.png";
}

public sealed class RzdiyHex166EnemyPower : EnemyHexPower;

/// <summary>敌方「符文圆顶」：敌人意图不可见。当前版本仅登记，效果待实现。</summary>
public sealed class RzdiyHex167EnemyRune : EnemyHexDisplayRelic
{
	protected override string IconFileName => "whiteHoleRune.png";
}

public sealed class RzdiyHex167EnemyPower : EnemyHexPower;

/// <summary>敌方「贪婪戒指」：玩家不能跳过卡牌选项。当前版本仅登记，效果待实现。</summary>
public sealed class RzdiyHex168EnemyRune : EnemyHexDisplayRelic
{
	protected override string IconFileName => "makeItMineRune.png";
}

public sealed class RzdiyHex168EnemyPower : EnemyHexPower
{
	[HarmonyPatch(typeof(Hook), nameof(Hook.ModifyCardRewardAlternatives))]
	[PackPatch("enemy-hex.rzdiy-168.no-skip-reward", "敌方海克斯：贪婪戒指")]
	private static class NoSkipRewardPatch
	{
		[HarmonyPostfix]
		private static void Postfix(Player player, List<CardRewardAlternative> alternatives)
		{
			if (player?.RunState is not { } runState || !EnemyHexState.IsActive<RzdiyHex168EnemyRune>(runState))
			{
				return;
			}

			alternatives.RemoveAll(static alternative => string.Equals(alternative.OptionId, "Skip", StringComparison.OrdinalIgnoreCase));
		}
	}
}

/// <summary>敌方「诅咒项链」：默认前方 3/2/1 层以外的房间类型不可见；火堆诅咒开启时改为只保留休息处（火堆）可见。</summary>
public sealed class RzdiyHex169EnemyRune : EnemyHexDisplayRelic
{
	protected override string IconFileName => "vakuuMockeryRune.png";
}

public sealed class RzdiyHex169EnemyPower : EnemyHexPower
{
	/// <summary>前方 3/2/1 层以外的房间类型一律显示为未知房间。只影响本机画面。</summary>
	[HarmonyPatch(typeof(NNormalMapPoint), "UpdateIcon")]
	[PackPatch("enemy-hex.rzdiy-169.room-type-icon", "敌方海克斯：诅咒项链")]
	private static class RoomTypeIconPatch
	{
		[HarmonyPostfix]
		private static void Postfix(NNormalMapPoint __instance)
		{
			if (!GodotObject.IsInstanceValid(__instance) || __instance.IsQueuedForDeletion())
			{
				return;
			}

			if (RunManager.Instance?.DebugOnlyGetState() is not { } runState
				|| !EnemyHexState.IsActive<RzdiyHex169EnemyRune>(runState))
			{
				return;
			}

			// 火堆诅咒开启时无视 3/2/1 层距离，只保留休息处；关闭时沿用旧的距离规则。
			int limit = runState.CurrentActIndex switch { 0 => 3, 1 => 2, _ => 1 };
			int currentRow = runState.CurrentMapCoord?.row ?? 0;
			if (!FireCurseRules.ShouldHideNormalMapPointByEnemyCurse(
				__instance.Point.PointType,
				FireCurseMap.IsEnemyCampfireCurseEnabled(runState),
				__instance.Point.coord.row,
				currentRow,
				limit))
			{
				return;
			}

			if (VanillaMembers.MapPointIcon?.GetValue(__instance) is TextureRect icon)
			{
				icon.Texture = ResourceLoader.Load<Texture2D>(NNormalMapPoint.IconPath("map_unknown"));
			}

			if (VanillaMembers.MapPointOutline?.GetValue(__instance) is TextureRect outline)
			{
				outline.Texture = ResourceLoader.Load<Texture2D>(NNormalMapPoint.OutlinePath("map_unknown"));
			}
		}
	}
}

/// <summary>敌方「小房子」：敌人获得 5 点基础生命上限，战斗开始时获得 5 点格挡和 1 点力量（按玩家人数提升）。</summary>
public sealed class RzdiyHex170EnemyRune : EnemyHexDisplayRelic
{
	protected override string IconFileName => "homeguardRune.png";
}

public sealed class RzdiyHex170EnemyPower : EnemyHexPower
{
	private static readonly ConditionalWeakTable<Creature, StrongBox<bool>> Applied = new();

	public override async Task AfterApplied(Creature? applier, CardModel? cardSource)
	{
		if (!Owner.IsAlive)
		{
			return;
		}

		StrongBox<bool> flag = Applied.GetValue(Owner, static _ => new StrongBox<bool>(false));
		if (flag.Value)
		{
			return;
		}

		flag.Value = true;
		int players = Math.Max(1, Owner.CombatState?.Players.Count ?? 1);
		await CreatureCmd.SetMaxHp(Owner, Owner.MaxHp + 5 * players);
		await CreatureCmd.GainBlock(Owner, 5 * players, ValueProp.Unpowered, null);
		await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Owner, 1m, Owner, null);
	}
}

/// <summary>敌方「次品淘汰」：玩家打出未升级的牌时，将其消耗。</summary>
public sealed class RzdiyHex171EnemyRune : EnemyHexDisplayRelic
{
	protected override string IconFileName => "shrinkEngineRune.png";
}

public sealed class RzdiyHex171EnemyPower : EnemyHexPower
{
	// 打出未升级的牌 → 打出后的「结果堆」改成消耗堆：走原版 CardCmd.Exhaust(带正常动画) 的路径。
	// 旧写法是在 AfterCardPlayed 里额外 CardCmd.Exhaust(skipVisuals:true)：那时牌还在 Play 堆、
	// 原版随后又因为牌已不在 Play 堆而跳过送牌动画 → 卡牌节点停在半空（卡出在空中）。
	public override CardLocation ModifyCardPlayResultLocation(CardModel card, bool isAutoPlay, ResourceInfo resources, CardLocation cardLocation)
	{
		if (CombatManager.Instance.IsOverOrEnding
			|| card.IsUpgraded
			|| card.Type is CardType.Status or CardType.Curse
			|| cardLocation.pileType == PileType.Exhaust
			|| card.Keywords.Contains(CardKeyword.Exhaust))
		{
			return cardLocation;
		}

		return new CardLocation(cardLocation.player, PileType.Exhaust, cardLocation.position);
	}
}

/// <summary>敌方「极速追杀」：每幕地图额外增加一层全是精英的节点。当前版本仅登记，效果待实现。</summary>
public sealed class RzdiyHex172EnemyRune : EnemyHexDisplayRelic
{
	protected override string IconFileName => "keystoneHunterRune.png";
}

public sealed class RzdiyHex172EnemyPower : EnemyHexPower;

/// <summary>敌方「不安油灯」：敌人给予的负面效果翻倍。当前版本仅登记，效果待实现。</summary>
public sealed class RzdiyHex185EnemyRune : EnemyHexDisplayRelic
{
	protected override string IconFileName => "mysteryRune.png";
}

public sealed class RzdiyHex185EnemyPower : EnemyHexPower
{
	public override bool TryModifyPowerAmountReceived(PowerModel canonicalPower, Creature target, decimal amount, Creature? applier, out decimal modifiedAmount)
	{
		modifiedAmount = amount;
		if (amount <= 0m
			|| target.Side != CombatSide.Player
			|| applier is not { Side: CombatSide.Enemy }
			|| canonicalPower.Type != PowerType.Debuff
			|| target.CombatState is not { } combatState
			|| combatState.Enemies.FirstOrDefault(static enemy => enemy.IsAlive) != Owner)
		{
			return false;
		}

		modifiedAmount = amount * 2m;
		return true;
	}
}

/// <summary>敌方「同生共死」：所有敌人获得生命链接。当前版本仅登记，效果待实现。</summary>
public sealed class RzdiyHex186EnemyRune : EnemyHexDisplayRelic
{
	protected override string IconFileName => "doubleExistenceRune.png";
}

public sealed class RzdiyHex186EnemyPower : EnemyHexPower
{
	// 「生命链接」是玩家可见的敌方 BUFF：显示图标、名称与说明（不可叠加）。
	protected override bool IsVisibleInternal => true;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Single;

	private const string LifeLinkWaitStateId = "RZDIY_LIFE_LINK_WAIT";
	private const string LifeLinkReviveStateId = "RZDIY_LIFE_LINK_REVIVE";

	private sealed class LifeLinkState
	{
		public bool IsReviving;
	}

	protected override object InitInternalData()
	{
		return new LifeLinkState();
	}

	private LifeLinkState Link => GetInternalData<LifeLinkState>();

	private bool HasOtherAliveEnemy()
	{
		return Owner.CombatState is { } combatState
			&& combatState.Enemies.Any(enemy => enemy != Owner && enemy.IsAlive);
	}

	// 其他「死而不移出战斗」的复活机制（仆从大师的 IllusionPower、千足虫的 ReattachPower、TestSubject 的 AdaptablePower、
	// WaterfallGiant 的 SteamEruptionPower 等）已经在用自己的 MoveState 安排复活。
	// 再让生命链接排一套会互相覆盖 MoveState：后设置的生效，另一套的 isReviving 永远清不掉 → ShouldAllowHitting 永久 false
	// → 敌人打不到、战斗卡死。这种敌人把死亡交给那套机制（同 仆从大师+炸弹人：幻像复活优先）。
	private bool HasOtherDeathKeeper(Creature creature)
	{
		return creature.Powers.Any(power => power is not RzdiyHex186EnemyPower && !power.ShouldCreatureBeRemovedFromCombatAfterDeath(creature));
	}

	// 生命链接（同生共死）：与其他敌人同生共死——只要还有别的敌人活着，死亡后 2 回合以 50% 生命复活。
	// 敌人每次死亡只处理一次：只有 Owner 自己的这个能力实例会处理（AfterDeath 的 creature == Owner 判断）。
	public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
	{
		if (wasRemovalPrevented || creature != Owner || Link.IsReviving || !SharedLifeReviveRules.CanBeginLifeLinkRevive(Owner.MaxHp, HasOtherAliveEnemy()) || HasOtherDeathKeeper(creature))
		{
			if (creature == Owner && Owner.MaxHp <= 0)
			{
				PackLog.Warn("RzdiyHex186", "life link revive skipped: owner max HP is 0 and cannot be restored by Heal; letting the enemy die normally.");
			}

			return;
		}

		Link.IsReviving = true;
		try
		{
			if (!ScheduleRevive())
			{
				Link.IsReviving = false;
				await CreatureCmd.Heal(Owner, Math.Max(1m, Math.Ceiling(Owner.MaxHp * 0.5m)));
			}
		}
		catch (Exception ex)
		{
			Link.IsReviving = false;
			PackLog.Warn("RzdiyHex186", $"life link revive setup failed: {ex.GetType().Name}: {ex.Message}");
		}
	}

	// 用怪物自己的 MoveState 排「等 1 个敌方回合 → 第 2 个敌方回合复活 → 回到原来的招式」。
	// 原版 ReattachPower / IllusionPower 也是这个做法：死亡后仍留在 Enemies 列表里，靠状态机走复活回合。
	private bool ScheduleRevive()
	{
		MonsterModel? monster = Owner.Monster;
		MonsterMoveStateMachine? machine = monster?.MoveStateMachine;
		if (monster == null || machine == null)
		{
			return false;
		}

		string? resumeStateId = null;
		for (int i = machine.StateLog.Count - 1; i >= 0; i--)
		{
			string id = machine.StateLog[i].Id;
			if (machine.States.ContainsKey(id))
			{
				resumeStateId = id;
				break;
			}
		}

		if (resumeStateId == null)
		{
			resumeStateId = machine.States.Values.OfType<MoveState>().Select(static state => state.Id).FirstOrDefault();
		}
		if (resumeStateId == null)
		{
			return false;
		}

		MoveState reviveState = new(LifeLinkReviveStateId, _ => ReviveFromLifeLinkAsync(), new HealIntent())
		{
			FollowUpStateId = resumeStateId,
		};
		MoveState waitState = new(LifeLinkWaitStateId, static _ => Task.CompletedTask)
		{
			FollowUpStateId = LifeLinkReviveStateId,
		};
		machine.States[LifeLinkWaitStateId] = waitState;
		machine.States[LifeLinkReviveStateId] = reviveState;
		monster.SetMoveImmediate(waitState, forceTransition: true);
		return true;
	}

	private async Task ReviveFromLifeLinkAsync()
	{
		if (Owner.IsAlive || Owner.CombatState == null || Owner.MaxHp <= 0)
		{
			if (Owner.MaxHp <= 0)
			{
				PackLog.Warn("RzdiyHex186", $"life link revive skipped: owner max HP became {Owner.MaxHp} while waiting to revive.");
			}

			Link.IsReviving = false;
			return;
		}

		// 关键：复活期间必须保持 IsReviving=true。
		// 否则此刻所有敌人都是死的、ShouldStopCombatFromEnding 变 false → CombatManager.IsEnding 变 true，
		// CreatureCmd.Heal 开头的「IsEnding 时敌人不能回血」守卫会直接 return —— 复活失败并把回合流卡死。
		// 2 回合后以生命上限 50% 的生命复活。
		// 大多数怪物没有原版「Revive」动画触发（只有千足虫之类有）：临时补一个 → 走原版 StartReviveAnim 的 Revive 分支，
		// 让复活后的待机动画回来（否则一直停在死亡动画）。
		HextechInternals.EnsureCreatureReviveAnimation(Owner);
		try
		{
			await CreatureCmd.Heal(Owner, Math.Max(1m, Math.Ceiling(Owner.MaxHp * 0.5m)));
		}
		finally
		{
			Link.IsReviving = false;
		}

		// 接续（Single）的规范 Amount 是 1；复活后若被外部改动（出现负数/层数异常），钉回 1。
		if (Amount != 1)
		{
			PackLog.Warn("RzdiyHex186", $"life link amount was {Amount} after revive; normalizing to 1.");
			SetAmount(1, silent: true);
		}

		await RemoveInvalidNegativePowersAsync();
	}

	public override bool ShouldCreatureBeRemovedFromCombatAfterDeath(Creature creature)
	{
		if (creature != Owner)
		{
			return true;
		}

		// MaxHp 归零后无法靠 Heal 复活：按普通死亡移出战斗，避免死敌人继续留场/走行动状态机。
		return !SharedLifeReviveRules.CanBeginLifeLinkRevive(Owner.MaxHp, HasOtherAliveEnemy());
	}

	public override bool ShouldPowerBeRemovedAfterOwnerDeath()
	{
		return false;
	}

	// 对齐千足虫的接续：不覆盖 ShouldStopCombatFromEnding —— 敌人全死光时战斗照常结算（不会无限复活）。

	public override bool ShouldAllowHitting(Creature creature)
	{
		return creature != Owner || !Link.IsReviving;
	}

	public override bool ShouldOwnerDeathTriggerFatal()
	{
		// 已交给别的复活机制（幻像等）时，致命判定也跟着那套走，和没有生命链接时一致。
		// MaxHp 归零时无法通过生命链接复活，按真正的致命处理（让弑神者/勤学精进等正常触发）。
		return HasOtherDeathKeeper(Owner) || !SharedLifeReviveRules.CanBeginLifeLinkRevive(Owner.MaxHp, HasOtherAliveEnemy());
	}

	// 复活后兜底：把不允許负数的负层数能力清掉（正常不会发生；防止旧存档/外部兼容层留下负数 buff）。
	private async Task RemoveInvalidNegativePowersAsync()
	{
		foreach (PowerModel power in Owner.Powers.Where(static p => p.Amount < 0 && !p.AllowNegative).ToList())
		{
			PackLog.Warn("RzdiyHex186", $"removing invalid negative power {power.Id} ({power.Amount}) after revive.");
			await PowerCmd.Remove(power);
		}
	}

	// 同生共死复活后的「临时 buff 结算」兼容：
	// 例：蟾蜍蝌蚪 SPIKEN 给自身 +2 荆棘；死亡时荆棘随死亡清理被移除；复活后它仍会做 SPIKE_SPIT（结算：荆棘 −2）。
	// 原版 PowerCmd.Apply 在「目标没有同类实例 + 负数」时直接新建负层数能力（不走 ShouldRemoveDueToAmount）→ 负层数 buff。
	// 对不允许负数（AllowNegative=false）且目标身上没有同类实例的负数应用，视为结算到 0：跳过本次应用。
	[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Commands.PowerCmd), nameof(MegaCrit.Sts2.Core.Commands.PowerCmd.Apply),
		typeof(PlayerChoiceContext), typeof(PowerModel), typeof(Creature), typeof(decimal), typeof(Creature), typeof(CardModel), typeof(bool))]
	[PackPatch("enemy-hex.rzdiy-186.negative-settlement-clamp", "同生共死：复活后临时 buff 结算不再产生负层数能力")]
	private static class NegativeSettlementClampPatch
	{
		[HarmonyPrefix]
		private static bool Prefix(PowerModel power, Creature target, decimal amount, ref Task __result)
		{
			if (amount >= 0m || power.AllowNegative || target.GetPower(power.Id) != null)
			{
				return true;
			}

			PackLog.Warn("RzdiyHex186", $"blocked negative power amount: {power.Id} {amount} (no existing instance) — treated as 0.");
			__result = Task.CompletedTask;
			return false;
		}
	}
}

/// <summary>敌方「图像损坏」：卡牌名称、效果描述与卡面全部变成毫无可读性的乱码。</summary>
internal static class RzdiyHex166ImageCorruption
{
	private const string Glyphs = "!@#$%^&*()-_=+;:',.<>?/~abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

	private const float SoftGlowAlpha = 0.3f;

	private static readonly Dictionary<string, Texture2D> PortraitCache = new();

	private static bool IsActive(CardModel card)
	{
		// 规范模型读 Owner 会抛 CanonicalModelException（日志里 NMapPointHistoryHoverTip 就因此整个提示不显示）：先判 IsCanonical。
		if (!card.IsCanonical && card.Owner?.RunState is { } runState)
		{
			return EnemyHexState.IsActive<RzdiyHex166EnemyRune>(runState);
		}

		return RunManager.Instance?.DebugOnlyGetState() is RunState currentRun && EnemyHexState.IsActive<RzdiyHex166EnemyRune>(currentRun);
	}

	[HarmonyPatch(typeof(CardModel), nameof(CardModel.Title), MethodType.Getter)]
	[PackPatch("enemy-hex.rzdiy-166.title-scramble", "敌方海克斯：图像损坏")]
	private static class TitleScramblePatch
	{
		[HarmonyPostfix]
		private static void Postfix(CardModel __instance, ref string __result)
		{
			if (IsActive(__instance) && !string.IsNullOrEmpty(__result))
			{
				__result = Gibberish(__instance.Id.Entry + "#title", 4, 10);
			}
		}
	}

	[HarmonyPatch(typeof(CardModel), nameof(CardModel.GetDescriptionForPile), typeof(PileType), typeof(Creature))]
	[PackPatch("enemy-hex.rzdiy-166.description-scramble", "敌方海克斯：图像损坏")]
	private static class DescriptionScramblePatch
	{
		[HarmonyPostfix]
		private static void Postfix(CardModel __instance, ref string __result)
		{
			if (IsActive(__instance) && !string.IsNullOrEmpty(__result))
			{
				__result = Gibberish(__instance.Id.Entry + "#desc", 24, 64);
			}
		}
	}

	[HarmonyPatch(typeof(CardModel), nameof(CardModel.GetDescriptionForUpgradePreview))]
	[PackPatch("enemy-hex.rzdiy-166.description-upgrade-preview", "敌方海克斯：图像损坏")]
	private static class UpgradePreviewScramblePatch
	{
		[HarmonyPostfix]
		private static void Postfix(CardModel __instance, ref string __result)
		{
			if (IsActive(__instance) && !string.IsNullOrEmpty(__result))
			{
				__result = Gibberish(__instance.Id.Entry + "#desc-upgrade", 24, 64);
			}
		}
	}

	[HarmonyPatch(typeof(CardModel), nameof(CardModel.Portrait), MethodType.Getter)]
	[PackPatch("enemy-hex.rzdiy-166.portrait-noise", "敌方海克斯：图像损坏")]
	private static class PortraitNoisePatch
	{
		[HarmonyPostfix]
		private static void Postfix(CardModel __instance, ref Texture2D __result)
		{
			if (IsActive(__instance))
			{
				__result = ScrambledPortrait(__instance, __result, 96);
			}
		}
	}

	[HarmonyPatch(typeof(CardModel), nameof(CardModel.BigPortrait), MethodType.Getter)]
	[PackPatch("enemy-hex.rzdiy-166.big-portrait-noise", "敌方海克斯：图像损坏")]
	private static class BigPortraitNoisePatch
	{
		[HarmonyPostfix]
		private static void Postfix(CardModel __instance, ref Texture2D __result)
		{
			if (IsActive(__instance))
			{
				__result = ScrambledPortrait(__instance, __result, 128);
			}
		}
	}

	[HarmonyPatch(typeof(NCardHighlight), nameof(NCardHighlight.AnimShow))]
	[PackPatch("enemy-hex.rzdiy-166.soften-playable-glow", "敌方海克斯：图像损坏")]
	private static class SoftenPlayableGlowPatch
	{
		[HarmonyPostfix]
		private static void Postfix(NCardHighlight __instance)
		{
			if (IsActiveInCurrentRun() && IsPlayableGlow(__instance.Modulate))
			{
				DimHighlight(__instance);
			}
		}
	}

	[HarmonyPatch(typeof(NHandCardHolder), nameof(NHandCardHolder.UpdateCard))]
	[PackPatch("enemy-hex.rzdiy-166.soften-hand-glow", "敌方海克斯：图像损坏")]
	private static class SoftenHandGlowPatch
	{
		[HarmonyPostfix]
		private static void Postfix(NHandCardHolder __instance)
		{
			if (IsActiveInCurrentRun() && __instance.CardNode?.CardHighlight is { } highlight && IsPlayableGlow(highlight.Modulate))
			{
				DimHighlight(highlight);
			}
		}
	}

	// 166 生效时把「可打出」的青色高光调暗：原版 playableColor(0, 0.957, 0.988, 0.98) 太刺眼。
	private static bool IsActiveInCurrentRun()
	{
		return RunManager.Instance.DebugOnlyGetState() is RunState runState
			&& EnemyHexState.IsActive<RzdiyHex166EnemyRune>(runState);
	}

	private static bool IsPlayableGlow(Color color)
	{
		return color.G > 0.8f && color.B > 0.8f && color.R < 0.25f;
	}

	private static void DimHighlight(NCardHighlight highlight)
	{
		Color color = highlight.Modulate;
		highlight.Modulate = new Color(color.R, color.G, color.B, color.A * SoftGlowAlpha);
	}

	// 完全重新生成的乱码：字符集与原文字无关，不用原字打乱，不保留任何可读片段。
	private static string Gibberish(string key, int minLength, int maxLength)
	{
		var rng = new Random(Seed(key));
		int length = rng.Next(minLength, maxLength + 1);
		char[] chars = new char[length];
		for (int i = 0; i < length; i++)
		{
			chars[i] = Glyphs[rng.Next(Glyphs.Length)];
		}

		return new string(chars);
	}

	// 卡面乱码（对玩家友好版）：原卡图切成 6×6 块，按固定种子打乱块序，每块用原图对应块中心的颜色填成马赛克。
	// 颜色和氛围仍来自原卡（玩家还能看出是哪张牌的感觉），但画面被打乱，不再是可读的原画。
	private static Texture2D ScrambledPortrait(CardModel card, Texture2D original, int size)
	{
		string key = card.Id.Entry + "#scrambled-" + size;
		if (PortraitCache.TryGetValue(key, out Texture2D? cached))
		{
			return cached;
		}

		Texture2D texture;
		try
		{
			texture = MosaicFromOriginal(original, key, size) ?? SoftNoise(key, size);
		}
		catch (Exception ex)
		{
			PackLog.Warn("RzdiyHex166", $"portrait scramble fallback: {ex.GetType().Name}: {ex.Message}");
			texture = SoftNoise(key, size);
		}

		PortraitCache[key] = texture;
		return texture;
	}

	private static Texture2D? MosaicFromOriginal(Texture2D original, string key, int size)
	{
		const int blocks = 16;
		Image? source;
		Rect2 area;
		if (original is AtlasTexture atlas && atlas.Atlas != null && atlas.Region.Size.X > 0f && atlas.Region.Size.Y > 0f)
		{
			source = atlas.Atlas.GetImage();
			area = atlas.Region;
		}
		else
		{
			source = original.GetImage();
			area = new Rect2(0, 0, source?.GetWidth() ?? 0, source?.GetHeight() ?? 0);
		}

		if (source == null || source.IsEmpty())
		{
			return null;
		}

		// 卡图图集是压缩纹理（VRAM 压缩）：直接 GetPixel 会报错并回退到兜底噪声 → 正常卡面显示成黑块。
		if (source.IsCompressed() && source.Decompress() != Error.Ok)
		{
			return null;
		}

		int sw = source.GetWidth();
		int sh = source.GetHeight();
		if (sw <= 0 || sh <= 0)
		{
			return null;
		}

		// 卡面画框不是正方形（约 4:3，原卡图 244×182 那种）：之前生成 size×size 的正方形马赛克，
		// 在画框里只占中间一块、四周留白。这里按原图 area 的宽高比算出高度（块仍为 16 列的正方形块），
		// 让马赛克刚好铺满画框。
		int blockSize = size / blocks;
		float aspect = area.Size.X > 0f && area.Size.Y > 0f ? area.Size.Y / area.Size.X : 1f;
		int rows = Math.Clamp((int)Math.Round(size * aspect / blockSize), 1, 64);
		int mosaicWidth = blocks * blockSize;
		int mosaicHeight = rows * blockSize;

		int[] order = new int[blocks * rows];
		for (int i = 0; i < order.Length; i++)
		{
			order[i] = i;
		}
		var rng = new Random(Seed(key));
		for (int i = order.Length - 1; i > 0; i--)
		{
			int j = rng.Next(i + 1);
			(order[i], order[j]) = (order[j], order[i]);
		}

		Image image = Image.CreateEmpty(mosaicWidth, mosaicHeight, false, Image.Format.Rgba8);
		for (int by = 0; by < rows; by++)
		{
			for (int bx = 0; bx < blocks; bx++)
			{
				int srcBlock = order[by * blocks + bx];
				int sbx = srcBlock % blocks;
				int sby = srcBlock / blocks;
				int px = Math.Clamp((int)(area.Position.X + (sbx + 0.5f) * area.Size.X / blocks), 0, sw - 1);
				int py = Math.Clamp((int)(area.Position.Y + (sby + 0.5f) * area.Size.Y / rows), 0, sh - 1);
				Color color = source.GetPixel(px, py);
				color.A = 1f;
				for (int y = 0; y < blockSize; y++)
				{
					for (int x = 0; x < blockSize; x++)
					{
						image.SetPixel(bx * blockSize + x, by * blockSize + y, color);
					}
				}
			}
		}

		return ImageTexture.CreateFromImage(image);
	}

	// 读不到原图时的兜底：低饱和度的柔和噪声（不是刺眼的 RGB 雪花）。
	private static Texture2D SoftNoise(string key, int size)
	{
		var rng = new Random(Seed(key));
		Image image = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
		for (int y = 0; y < size; y++)
		{
			for (int x = 0; x < size; x++)
			{
				float v = 0.22f + 0.16f * (float)rng.NextDouble();
				image.SetPixel(x, y, new Color(v * 0.85f, v * 0.9f, v, 1f));
			}
		}

		return ImageTexture.CreateFromImage(image);
	}

	private static int Seed(string key)
	{
		int seed = 17;
		foreach (char c in key)
		{
			seed = unchecked(seed * 31 + c);
		}

		return seed;
	}
}
