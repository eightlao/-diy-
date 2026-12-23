using System.Reflection;
using HarmonyLib;
using System.Runtime.CompilerServices;
using HextechRunesrzdiy180;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunes;

// ============================================================================
// 第 7 组：13 条「敌方海克斯」（RzdiyBatchEnemyCatalog.RegisterAll 统一登记）。
//
// 展示遗物：
//   036 认知偏差 → 复用 RzdiyHex035Rune     042 弱击 → 复用 RzdiyHex041Rune
//   044 超前消费 → 复用 RzdiyHex043Rune     048 谁选的硫磺！→ 复用 RzdiyHex047Rune
//   095 安东尼的怨恨 → 复用 RzdiyHex096Rune  120 孤注一掷 → 复用 RzdiyHex119Rune
//   121 自动防御 → 复用 RzdiyHex110Rune      128 撵轧 → 复用 RzdiyHex127Rune
//   140 强力护盾 → 专用展示 RzdiyHex140Rune   146 能量汲取 → 复用 RzdiyHex145Rune
//   124 祸不单行 / 125 痛苦永存 / 126 黑蜡烛 → 新建展示用 RelicModel（RzdiyHex12xEnemyRune）。
//
// 强度档位（amountAct1/2/3）见 RzdiyBatchEnemyCatalog 各项注释。
// ============================================================================

/// <summary>13 条敌方海克斯共用的小工具。</summary>
internal static class RzdiyEnemyHexShared
{
	internal const string MainRelicImages = "res://HextechRunes/images/relics/";

	/// <summary>
	/// 同一个敌方海克斯会给每个敌人各施加一份 Power；全局类效果（改玩家、全局计数）只允许由
	/// “存活、带这个 Power 的敌人中 CombatId 最小者”执行一次，避免按敌人数重复结算。
	/// </summary>
	internal static bool IsLeadInstance<T>(PowerModel self) where T : PowerModel
	{
		ICombatState? combatState = self.Owner.CombatState;
		if (combatState == null)
		{
			return false;
		}

		uint selfId = self.Owner.CombatId ?? uint.MaxValue;
		foreach (Creature enemy in combatState.Enemies)
		{
			if (!enemy.IsAlive || enemy.GetPower<T>() == null)
			{
				continue;
			}

			if ((enemy.CombatId ?? uint.MaxValue) < selfId)
			{
				return false;
			}
		}

		return true;
	}

	internal static IEnumerable<Player> GetAlivePlayers(ICombatState combatState)
	{
		return combatState.Players.Where(static player => !player.Creature.IsDead);
	}

	internal static int TierValue(IRunState runState, int act1, int act2, int act3)
	{
		int tier = Math.Clamp(runState.CurrentActIndex + 1, 1, 3);
		return tier == 1 ? act1 : tier == 2 ? act2 : act3;
	}

	internal static CardModel CreateRandomStatusCard(ICombatState combatState, Player player, int index)
	{
		return index switch
		{
			0 => combatState.CreateCard<Burn>(player),
			1 => combatState.CreateCard<Dazed>(player),
			2 => combatState.CreateCard<Slimed>(player),
			3 => combatState.CreateCard<Wound>(player),
			_ => combatState.CreateCard<MegaCrit.Sts2.Core.Models.Cards.Void>(player)
		};
	}
}

// ============================================================================
// 124 / 125 / 126 的展示遗物（没有同名玩家海克斯类，只能新建）。
// 图标借用 HextechRunes 本体已有图标；标题/enemyDescription 由 lead 在本地化里补齐：
//   RZDIY_HEX124_ENEMY_RUNE.title / rzdiyHex124EnemyRune.enemyDescription
//   RZDIY_HEX125_ENEMY_RUNE.title / rzdiyHex125EnemyRune.enemyDescription
//   RZDIY_HEX126_ENEMY_RUNE.title / rzdiyHex126EnemyRune.enemyDescription
// ============================================================================

/// <summary>敌方海克斯「祸不单行」的展示遗物（实际效果在 RzdiyHex124EnemyPower）。</summary>
public sealed class RzdiyHex124EnemyRune : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Starter;

	public override string PackedIconPath => RzdiyEnemyHexShared.MainRelicImages + "corruptedBranchRune.png";

	protected override string PackedIconOutlinePath => PackedIconPath;

	protected override string BigIconPath => PackedIconPath;
}

/// <summary>敌方海克斯「痛苦永存」的展示遗物（实际效果在 RzdiyHex125EnemyPower 与 125 钩子）。</summary>
public sealed class RzdiyHex125EnemyRune : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Starter;

	public override string PackedIconPath => RzdiyEnemyHexShared.MainRelicImages + "forgottenSoulRune.png";

	protected override string PackedIconOutlinePath => PackedIconPath;

	protected override string BigIconPath => PackedIconPath;
}

/// <summary>敌方海克斯「黑蜡烛」的展示遗物（实际效果在 126 钩子：牌组诅咒获得永恒）。</summary>
public sealed class RzdiyHex126EnemyRune : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Starter;

	public override string PackedIconPath => RzdiyEnemyHexShared.MainRelicImages + "blackCandleRune.png";

	protected override string PackedIconOutlinePath => PackedIconPath;

	protected override string BigIconPath => PackedIconPath;
}

// ============================================================================
// 036 认知偏差（敌方，金色，一层不出现）
// 原文：将你上1/2/3张获得的牌变化带有固有的认知偏差。
// 敌方海克斯取得（落定）后，把每名玩家牌组最后 1/2/3 张获得的牌（牌组顺序）变为
// 「认知偏差」并使其获得固有。和 RzdiyHex035Rune 一样用持久固有追踪，防止读档/重进战斗丢词条。
// 2026-12-21：触发节点改为「拿到就触发」——挂在 HextechMayhemModifier.SetMonsterHexesForAct postfix。
// 2026-12-21 round110：isAvailable 加「所有玩家角色都是故障机器人时不出现」（Is036Available）。
// 仅当该 stage 的最终列表从无到有出现 035 时触发一次；不再挂 AfterRoomEntered，因此 QuickSL/重启房间
// 读档重进不会重复变化（旧实现会在重进第一个房间时多赛牌）。后续幕沿用时不重复触发。
// ============================================================================

internal static class RzdiyHex036Activation
{
	private static readonly ConditionalWeakTable<IRunState, HashSet<int>> AppliedStages = new();
	private static readonly object Gate = new();

	/// <summary>SetMonsterHexesForAct postfix 调用：只有 035 从“之前没有”变为“这次有”才触发一次。</summary>
	internal static void TryScheduleFromHexSet(object? modifier, int stageIndex)
	{
		if (modifier == null)
		{
			return;
		}

		try
		{
			Type modifierType = modifier.GetType();
			int? kind = PackEnemyHexState.FindKind(typeof(RzdiyHex035Rune));
			if (kind is not { } wanted)
			{
				return;
			}

			object? nowList = modifierType.GetMethod("GetMonsterHexesForAct", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
				?.Invoke(modifier, [stageIndex]);
			object? beforeList = modifierType.GetMethod("GetActiveMonsterHexesBeforeAct", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
				?.Invoke(modifier, [stageIndex]);
			if (!ContainsHexKind(nowList, wanted) || ContainsHexKind(beforeList, wanted))
			{
				return;
			}

			IRunState? runState = modifierType.GetProperty("ActiveRunState", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
				?.GetValue(modifier) as IRunState;
			if (runState == null)
			{
				return;
			}

			lock (Gate)
			{
				if (!AppliedStages.GetOrCreateValue(runState).Add(stageIndex))
				{
					return;
				}
			}

			HextechLog.Info("RzdiyHex036", $"acquired at stage={stageIndex}; apply immediately");
			TaskHelper.RunSafely(ApplyAsync(runState));
		}
		catch (Exception ex)
		{
			HextechLog.Warn("RzdiyHex036", $"acquire trigger failed: {ex.GetType().Name}: {ex.Message}");
		}
	}

	private static bool ContainsHexKind(object? listValue, int kind)
	{
		if (listValue is not System.Collections.IEnumerable list)
		{
			return false;
		}

		foreach (object? value in list)
		{
			if (value != null && Convert.ToInt32(value) == kind)
			{
				return true;
			}
		}

		return false;
	}

	private static async Task ApplyAsync(IRunState runState)
	{
		int count = RzdiyEnemyHexShared.TierValue(runState, 1, 2, 3);
		foreach (Player player in runState.Players)
		{
			if (player.Creature.IsDead)
			{
				continue;
			}

			// 牌组底层按获得顺序追加；「上 N 张获得的牌」= 牌组末尾 N 张尚可变化、且不是认知偏差的牌。
			List<CardModel> candidates = player.Deck.Cards
				.Where(static card => card.IsTransformable && card is not BiasedCognition)
				.TakeLast(count)
				.ToList();
			if (candidates.Count == 0)
			{
				continue;
			}

			List<CardTransformation> transformations = new(candidates.Count);
			foreach (CardModel card in candidates)
			{
				CardModel replacement = player.RunState.CreateCard<BiasedCognition>(player);
				transformations.Add(CardTransformUpgradeHelper.CreateFixedReplacementTransformation(card, replacement));
			}

			IEnumerable<CardPileAddResult> results = await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout);
			foreach (CardPileAddResult result in results)
			{
				CardModel transformed = result.cardAdded;
				if (transformed == null)
				{
					continue;
				}

				HextechRunesApi.TrackPersistentInnate(transformed);
				CardCmd.ApplyKeyword(transformed, CardKeyword.Innate);
			}
		}
	}
}

/// <summary>036 的占位 Power：真正的一次性变化在 RzdiyHex036Activation；只保留读档后恢复固有词条用。</summary>
public sealed class RzdiyHex036EnemyPower : PowerModel
{
	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override bool IsVisibleInternal => false;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => Array.Empty<IHoverTip>(); // 文本严格对齐 H：不显示额外悬浮提示

	public override Task AfterCardEnteredCombat(CardModel card)
	{
		if (card.Owner is Player
			&& card.DeckVersion != null
			&& HextechRunesApi.IsPersistentInnateTracked(card.DeckVersion)
			&& !card.Keywords.Contains(CardKeyword.Innate))
		{
			HextechRunesApi.RestorePersistentInnate(card);
		}

		return Task.CompletedTask;
	}
}

// ============================================================================
// 036 拿到就触发：HextechMayhemModifier.SetMonsterHexesForAct postfix（动态反射，不改本体）
// 只在 035 从无到有进入某个 stage 的最终敌方海克斯列表时调度；设置界面确认之前不会提前触发。
// ============================================================================

[HarmonyPatch]
internal static class RzdiyHex036EnemyHexAcquiredHook
{
	[HarmonyTargetMethod]
	private static MethodBase? TargetMethod()
	{
		Type? modifierType = typeof(HextechRelicBase).Assembly.GetType("HextechRunes.HextechMayhemModifier");
		return modifierType?
			.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
			.FirstOrDefault(static method => method.Name == "SetMonsterHexesForAct" && method.GetParameters().Length == 2);
	}

	[HarmonyPostfix]
	private static void Postfix(object __instance, object[] __args)
	{
		try
		{
			if (__args.Length > 0)
			{
				RzdiyHex036Activation.TryScheduleFromHexSet(__instance, Convert.ToInt32(__args[0]));
			}
		}
		catch (Exception ex)
		{
			PackLog.Warn("RzdiyEnemy13", $"036 acquire hook failed: {ex.GetType().Name}: {ex.Message}");
		}
	}
}

// ============================================================================
// 042 弱击（敌方，银色）
// 原文：敌人给予的虚弱翻倍。
// 与 RzdiyHex041Rune 同一钩子：本敌人（Power 持有者）给予的 WeakPower 数值 ×2。
// ============================================================================

public sealed class RzdiyHex042EnemyPower : PowerModel
{
	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override bool IsVisibleInternal => false;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => Array.Empty<IHoverTip>(); // 文本严格对齐 H：不显示额外悬浮提示

	public override decimal ModifyPowerAmountGivenMultiplicative(PowerModel power, Creature giver, decimal amount, Creature target, CardModel cardSource)
	{
		if (power is not WeakPower
			|| giver != Owner
			|| amount <= 0m
			|| target == null
			|| target.Side == Owner.Side)
		{
			return 1m;
		}

		return 2m;
	}
}

// ============================================================================
// 044 超前消费（敌方，棱彩）
// 原文：你的前2/3/4个属性锻造器费用翻倍。
// 属性锻造器只在商店有「费用」：随机属性锻造器商店条目（RandomForgeShopRelic）。
// 当前幕里该玩家已购买（AfterItemPurchased）的随机属性锻造器不足 2/3/4 个时，
// Hook.ModifyMerchantPrice 的最终价格（折后）翻倍；达到次数后恢复正常价。
// ============================================================================

internal static class RzdiyHex044State
{
	private sealed class Counter
	{
		internal int Act = -1;
		internal int Count;
	}

	private static readonly ConditionalWeakTable<IRunState, Dictionary<ulong, Counter>> Counters = new();

	internal static int GetCount(IRunState runState, ulong netId)
	{
		if (!Counters.TryGetValue(runState, out Dictionary<ulong, Counter>? byNetId)
			|| !byNetId.TryGetValue(netId, out Counter? counter))
		{
			return 0;
		}

		if (counter.Act != runState.CurrentActIndex)
		{
			counter.Act = runState.CurrentActIndex;
			counter.Count = 0;
		}

		return counter.Count;
	}

	internal static void Record(IRunState runState, ulong netId)
	{
		Dictionary<ulong, Counter> byNetId = Counters.GetOrCreateValue(runState);
		if (!byNetId.TryGetValue(netId, out Counter? counter))
		{
			counter = new Counter();
			byNetId[netId] = counter;
		}

		if (counter.Act != runState.CurrentActIndex)
		{
			counter.Act = runState.CurrentActIndex;
			counter.Count = 0;
		}

		counter.Count++;
	}
}

[HarmonyPatch(typeof(Hook), nameof(Hook.ModifyMerchantPrice), typeof(IRunState), typeof(Player), typeof(MerchantEntry), typeof(decimal))]
internal static class RzdiyHex044PriceHook
{
	[HarmonyPostfix]
	private static void Postfix(IRunState runState, Player player, MerchantEntry entry, ref decimal __result)
	{
		if (__result <= 0m
			|| entry is not MerchantRelicEntry relicEntry
			|| relicEntry.Model is not RandomForgeShopRelic
			|| !PackEnemyHexState.IsActive(runState, typeof(RzdiyHex043Rune)))
		{
			return;
		}

		int limit = RzdiyEnemyHexShared.TierValue(runState, 2, 3, 4);
		if (RzdiyHex044State.GetCount(runState, player.NetId) >= limit)
		{
			return;
		}

		__result *= 2m;
	}
}

[HarmonyPatch(typeof(Hook), nameof(Hook.AfterItemPurchased), typeof(IRunState), typeof(Player), typeof(MerchantEntry), typeof(int))]
internal static class RzdiyHex044PurchaseHook
{
	[HarmonyPostfix]
	private static void Postfix(IRunState runState, Player player, MerchantEntry itemPurchased, int goldSpent)
	{
		if (itemPurchased is MerchantRelicEntry relicEntry && relicEntry.Model is RandomForgeShopRelic)
		{
			RzdiyHex044State.Record(runState, player.NetId);
		}
	}
}

/// <summary>044 的占位 Power（实际效果在 044 的 Harmony 钩子里）。</summary>
public sealed class RzdiyHex044EnemyPower : PowerModel
{
	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override bool IsVisibleInternal => false;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => Array.Empty<IHoverTip>(); // 文本严格对齐 H：不显示额外悬浮提示
}

// ============================================================================
// 048 谁选的硫磺！（联机敌方，金色；isAvailable 只允许联机局）
// 2026-12-23 round146：E80 改为「回合开始，我方所有成员获得两点力量，每有一个友方因此获得力量，所有敌人便获得0/1/1点力量」。
// 玩家回合开始时：所有存活玩家获得 2 点力量；统计实际因此获得力量的友方数 n，
// 再给所有敌人 n × (0/1/1) 点力量。
// amountAct1/2/3 编码为 1/2/2：Amount-1 才是额外值 0/1/1（层数 0 的档位无法施加 Power）。
// ============================================================================

public sealed class RzdiyHex048EnemyPower : PowerModel
{
	private const decimal BaseStrengthGain = 2m;

	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override bool IsVisibleInternal => false;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => Array.Empty<IHoverTip>(); // 文本严格对齐 H：不显示额外悬浮提示

	public override async Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		if (side != CombatSide.Player
			|| Owner.IsDead
			|| !RzdiyEnemyHexShared.IsLeadInstance<RzdiyHex048EnemyPower>(this))
		{
			return;
		}

		// 2026-12-23 round155：“我方所有成员”包含所有玩家侧生物（含奥斯提等宠物/召唤物），不能只遍历 Players。
		List<Creature> allies = combatState.Allies
			.Where(static ally => ally != null && ally.IsAlive)
			.OrderBy(static ally => ally.IsPlayer ? ally.Player.NetId : 0UL)
			.ThenBy(static ally => ally.CombatId ?? uint.MaxValue)
			.ToList();
		if (allies.Count == 0)
		{
			return;
		}

		int strengthened = 0;
		foreach (Creature ally in allies)
		{
			try
			{
				int before = ally.GetPowerAmount<StrengthPower>();
				await PowerCmd.Apply<StrengthPower>(choiceContext, ally, BaseStrengthGain, Owner, null);
				if (ally.GetPowerAmount<StrengthPower>() > before)
				{
					strengthened++;
				}
			}
			catch (Exception ex)
			{
				HextechLog.Warn("RzdiyHex048", $"all-ally Strength apply failed: target={ally.CombatId} error={ex.GetType().Name}: {ex.Message}");
			}
		}

		int extraPerAlly = Math.Max(0, Amount - 1);
		if (strengthened <= 0 || extraPerAlly <= 0)
		{
			return;
		}

		List<Creature> enemies = combatState.Enemies.Where(static enemy => enemy.IsAlive).ToList();
		if (enemies.Count == 0)
		{
			return;
		}

		decimal extra = (decimal)extraPerAlly * strengthened;
		Flash();
		foreach (Creature enemy in enemies)
		{
			await PowerCmd.Apply<StrengthPower>(choiceContext, enemy, extra, Owner, null);
		}
	}
}

// ============================================================================

// 095 安东尼的怨恨（敌方，金色）
// 原文：你删牌会失去4/8/12生命。
// 原版「删牌」= CardPileCmd.RemoveFromDeck → Hook.BeforeCardRemoved。
// 在该钩子后缀里：当前幕 1/2/3 → 该玩家失去 4/8/12 点生命（SetCurrentHp，可致死）。
// ============================================================================

[HarmonyPatch(typeof(Hook), nameof(Hook.BeforeCardRemoved), typeof(IRunState), typeof(CardModel))]
internal static class RzdiyHex095Hook
{
	[HarmonyPostfix]
	private static void Postfix(IRunState runState, CardModel card)
	{
		if (!PackEnemyHexState.IsActive(runState, typeof(RzdiyHex096Rune)) || card?.Owner is not { } owner)
		{
			return;
		}

		Creature creature = owner.Creature;
		if (creature.IsDead)
		{
			return;
		}

		int loss = RzdiyEnemyHexShared.TierValue(runState, 4, 8, 12);
		int hp = Math.Max(0, creature.CurrentHp - loss);
		if (hp == creature.CurrentHp)
		{
			return;
		}

		TaskHelper.RunSafely(CreatureCmd.SetCurrentHp(creature, hp));
	}
}

/// <summary>095 的占位 Power（实际效果在 RzdiyHex095Hook）。</summary>
public sealed class RzdiyHex095EnemyPower : PowerModel
{
	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override bool IsVisibleInternal => false;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => Array.Empty<IHoverTip>(); // 文本严格对齐 H：不显示额外悬浮提示
}

// ============================================================================
// 120 孤注一掷（敌方，金色）— 2026-12-21 新效果：效果与孤注一掷都给予敌方（不再给玩家加牌）。
// 敌方回合开始时（AfterSideTurnStart，旧格挡已清空），所有存活敌人获得 25/45/120 格挡，并各获得 TheGambitPower。
// TheGambitPower 原版对任意 owner 生效（AfterDamageReceived 只看 target == Owner），不需要另写对称逻辑。
// 旧实现（AfterPlayerTurnStart 给玩家格挡 + AfterRoomEntered 给玩家牌组加 TheGambit 牌）已移除。
// ============================================================================

public sealed class RzdiyHex120EnemyPower : PowerModel
{
	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override bool IsVisibleInternal => false;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => Array.Empty<IHoverTip>(); // 文本严格对齐 H：不显示额外悬浮提示

	public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		if (side != CombatSide.Enemy
			|| Owner.IsDead
			|| !RzdiyEnemyHexShared.IsLeadInstance<RzdiyHex120EnemyPower>(this))
		{
			return;
		}

		List<Creature> enemies = combatState.Enemies.Where(static enemy => enemy.IsAlive).ToList();
		if (enemies.Count == 0)
		{
			return;
		}

		PlayerChoiceContext choiceContext = new ThrowingPlayerChoiceContext();
		Flash();
		foreach (Creature enemy in enemies)
		{
			await CreatureCmd.GainBlock(enemy, Amount, ValueProp.Unpowered, null);
			if (enemy.GetPower<TheGambitPower>() == null)
			{
				await PowerCmd.Apply<TheGambitPower>(choiceContext, enemy, 1m, Owner, null);
			}
		}
	}
}

// ============================================================================
// 121 自动防御（敌方，银色）
// 原文：回合结束时，如果没有格挡，则获得5/10/15点格挡。
// 玩家侧回合结束前（BeforeSideTurnEnd，和 RzdiyHex110Rune 同节奏）：每个没有格挡的存活玩家
// 获得 5/10/15 点格挡（该格挡可挡住接下来的敌人回合）。
// ============================================================================

public sealed class RzdiyHex121EnemyPower : PowerModel
{
	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override bool IsVisibleInternal => false;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => Array.Empty<IHoverTip>(); // 文本严格对齐 H：不显示额外悬浮提示

	public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side != CombatSide.Player
			|| Owner.IsDead
			|| !RzdiyEnemyHexShared.IsLeadInstance<RzdiyHex121EnemyPower>(this))
		{
			return;
		}

		ICombatState? combatState = Owner.CombatState;
		if (combatState == null)
		{
			return;
		}

		foreach (Player player in RzdiyEnemyHexShared.GetAlivePlayers(combatState))
		{
			Creature creature = player.Creature;
			if (creature.Block > 0)
			{
				continue;
			}

			await CreatureCmd.GainBlock(creature, Amount, ValueProp.Unpowered, null);
		}
	}
}

// ============================================================================
// 124 祸不单行（敌方，棱彩）
// 原文：当你生成/获得/抽到一张状态牌时，随机生成1/1/2张状态牌到弃牌堆中。
// 触发：AfterCardGeneratedForCombat（生成）、AfterCardDrawn（抽到）、
// AfterCardChangedPiles 从弃牌/消耗堆拿到手（获得）。
// 只由领头的敌人 Power 实例处理（否则每个敌人都会触发一遍）；自己生成的状态牌用 _generating 防递归。
// ============================================================================

public sealed class RzdiyHex124EnemyPower : PowerModel
{
	// 单线程主循环里的重入保护：自己生成的 1/1/2 张状态牌不再触发下一次「祸不单行」。
	private static bool _generating;

	// 稳定随机盐的序号（每个敌人实例各记，领头的死了换人时序号重新从 0 开始，不影响正确性）。
	private int _procOrdinal;

	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override bool IsVisibleInternal => false;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => Array.Empty<IHoverTip>(); // 文本严格对齐 H：不显示额外悬浮提示

	public override async Task AfterCardGeneratedForCombat(CardModel card, Player creator)
	{
		await TryTriggerAsync(card, "generated");
	}

	public override async Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
	{
		await TryTriggerAsync(card, "drawn");
	}

	public override async Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel clonedBy)
	{
		if (card.Pile?.Type != PileType.Hand
			|| oldPileType is PileType.Draw or PileType.Hand or PileType.None)
		{
			return;
		}

		await TryTriggerAsync(card, "gained");
	}

	private async Task TryTriggerAsync(CardModel card, string source)
	{
		if (_generating || card == null || card.Type != CardType.Status)
		{
			return;
		}

		Player? owner = card.Owner;
		if (owner == null || owner.Creature.IsDead)
		{
			return;
		}

		ICombatState? combatState = owner.Creature.CombatState;
		if (combatState == null || combatState != Owner.CombatState)
		{
			return;
		}

		if (!RzdiyEnemyHexShared.IsLeadInstance<RzdiyHex124EnemyPower>(this))
		{
			return;
		}

		int count = Amount;
		if (count <= 0)
		{
			return;
		}

		RunState runState = (RunState)owner.RunState;
		_generating = true;
		try
		{
			for (int i = 0; i < count; i++)
			{
				int index = HextechStableRandom.Index(
					runState,
					5,
					"rzdiy-enemy-124-status",
					HextechStableRandom.PlayerKey(owner),
					combatState.RoundNumber.ToString(),
					_procOrdinal.ToString(),
					source);
				_procOrdinal++;
				CardModel generated = RzdiyEnemyHexShared.CreateRandomStatusCard(combatState, owner, index);
				await HextechCardGeneration.AddGeneratedCardToCombat(
					generated,
					PileType.Discard,
					addedByPlayer: false,
					previewNonHandAdds: false);
			}
		}
		finally
		{
			_generating = false;
		}
	}
}

// ============================================================================
// 125 痛苦永存（敌方，棱彩）
// 原文：你的诅咒和状态牌无法消耗（类似死灵诅咒无论如何消耗都会回手），诅咒牌获得永恒。
// 2026-12-22 round130：按 StS1 蓝蜡烛×死灵诅咒的交互重做——不再静默拦截/取消消耗，也不删「消耗」关键词；
// 让消耗真实发生（进消耗堆 + 历史 + 全部 AfterCardExhausted 效果：暗影拥抱/无痛/130 重打等照常触发），
// 之后把被 125 保护的状态/诅咒牌回手（Hook.AfterCardExhausted Postfix 等所有消耗时钩子跑完再补回）。
// 死灵诅咒自己的 AfterCardExhausted 仍可在更早的钩子里回手；若它被 130 等先重打/移到弃牌堆，
// 我们自己的处理器也会在 Pile!=Exhaust 时继续回手（见 RzdiyNecronomicurseCard）。
// ② 牌组里的诅咒牌获得「永恒」（CardKeyword.Eternal，不能从牌组移除或变化）。
// ============================================================================

public sealed class RzdiyHex125EnemyPower : PowerModel
{
	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override bool IsVisibleInternal => false;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => Array.Empty<IHoverTip>(); // 文本严格对齐 H：不显示额外悬浮提示

}

internal static class RzdiyHex125ExhaustHook
{
	internal static bool IsProtected(CardModel card)
	{
		if (card.Owner == null || card.Type is not (CardType.Status or CardType.Curse))
		{
			return false;
		}

		ICombatState? combatState = card.Owner.Creature.CombatState;
		return combatState != null && PackEnemyHexState.IsActive(combatState.RunState, typeof(RzdiyHex125EnemyRune));
	}
}

// 2026-12-22 round130：125 的「回手」从 CardCmd.Exhaust Prefix（静默取消消耗）改为正常消耗后的回收入手。
// Hook.AfterCardExhausted 是整组消耗时效果的最后一步：此时其它效果（含 130 的重打）都可能改了牌堆位置；
// 只要受保护牌还没回到手牌，就补一次 CardPileCmd.Add(Hand)。Necronomicurse 自己的 AfterCardExhausted
// 已经回手时此处 Pile==Hand 会跳过，不会重复添加。
[HarmonyPatch(typeof(Hook), nameof(Hook.AfterCardExhausted), typeof(ICombatState), typeof(PlayerChoiceContext), typeof(CardModel), typeof(bool))]
internal static class RzdiyHex125ExhaustReturnPatch
{
	[HarmonyPostfix]
	private static void Postfix(CardModel card, ref Task __result)
	{
		if (!RzdiyHex125ExhaustHook.IsProtected(card))
		{
			return;
		}

		__result = ReturnToHandAfterExhaustAsync(__result, card);
	}

	private static async Task ReturnToHandAfterExhaustAsync(Task original, CardModel card)
	{
		await original;
		if (!RzdiyHex125ExhaustHook.IsProtected(card) || card.Pile == null || card.Pile.Type == PileType.Hand)
		{
			return;
		}

		HextechLog.Info("RzdiyHex125", $"exhaust-triggered return to hand: {card.Id.Entry} from {card.Pile.Type}");
		await CardPileCmd.Add(card, PileType.Hand);
	}
}

/// <summary>126 黑蜡烛（敌方，银色）：你的所有诅咒获得永恒。占位 Power（效果在 RzdiyHexEternalKeyword）。</summary>
public sealed class RzdiyHex126EnemyPower : PowerModel
{
	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override bool IsVisibleInternal => false;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => Array.Empty<IHoverTip>(); // 文本严格对齐 H：不显示额外悬浮提示
}

internal static class RzdiyHexEternalKeyword
{
	internal static void TryApply(IRunState runState)
	{
		bool hex125 = PackEnemyHexState.IsActive(runState, typeof(RzdiyHex125EnemyRune));
		bool hex126 = PackEnemyHexState.IsActive(runState, typeof(RzdiyHex126EnemyRune));
		if (!hex125 && !hex126)
		{
			return;
		}

		foreach (Player player in runState.Players)
		{
			if (player.Creature.IsDead)
			{
				continue;
			}

			foreach (CardModel card in player.Deck.Cards)
			{
				if (card.Type == CardType.Curse && !card.Keywords.Contains(CardKeyword.Eternal))
				{
					card.AddKeyword(CardKeyword.Eternal);
				}
			}
		}
	}
}

// ============================================================================
// 128 撵轧（敌方，金色）
// 新效果（2026-12-21）：所有敌人真正获得 50 层原版「残酷」（CrueltyPower）：拥有者攻击易伤目标时，
// 在易伤倍率上额外 +Amount%（数值 50 → +50%）。原版 VulnerablePower.ModifyDamageMultiplicative 会取
// dealer.GetPower<CrueltyPower>()，所以敌人持有它即可按原版规则生效，无需自写敌方版。
// RzdiyHex128EnemyPower 仍是登记用的占位 Power；AfterApplied 时给所有存活敌人（含战中新出现的敌人）补上
// 原版 CrueltyPower 50 层。旧的 RzdiyHex128CrueltyPatch 仅保留为“敌人已有占位但尚无 CrueltyPower”的兜底，
// 一旦 CrueltyPower 已存在立即 return，避免双倍 +50%。
// ============================================================================

public sealed class RzdiyHex128EnemyPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override bool IsVisibleInternal => false;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => Array.Empty<IHoverTip>(); // 文本严格对齐 H：不显示额外悬浮提示

	public override async Task AfterApplied(Creature? applier, CardModel? cardSource)
	{
		if (Owner.CombatState is not { } combatState)
		{
			return;
		}

		List<Creature> enemies = combatState.Enemies.Where(static enemy => enemy.IsAlive).ToList();
		if (enemies.Count == 0)
		{
			return;
		}

		PlayerChoiceContext choiceContext = new ThrowingPlayerChoiceContext();
		foreach (Creature enemy in enemies)
		{
			if (enemy.GetPower<CrueltyPower>() == null)
			{
				await PowerCmd.Apply<CrueltyPower>(choiceContext, enemy, Amount, Owner, null);
			}
		}
	}
}

[HarmonyPatch(typeof(VulnerablePower), nameof(VulnerablePower.ModifyDamageMultiplicative))]
internal static class RzdiyHex128CrueltyPatch
{
	[HarmonyPostfix]
	private static void Postfix(VulnerablePower __instance, Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay, ref decimal __result)
	{
		if (dealer == null
			|| target == null
			|| __instance.Owner != target
			|| !props.IsPoweredAttack())
		{
			return;
		}

		// 新效果已在 AfterApplied 给敌人挂上原版 CrueltyPower（会走原版倍率）；一旦已有它就不重复加。
		if (dealer.GetPower<CrueltyPower>() != null)
		{
			return;
		}

		RzdiyHex128EnemyPower? cruelty = dealer.GetPower<RzdiyHex128EnemyPower>();
		if (cruelty == null || cruelty.Amount <= 0)
		{
			return;
		}

		// 兼容旧存档/极少数 AfterApplied 未跑到的路径：保持原兜底 +Amount%。
		__result += (decimal)cruelty.Amount / 100m;
	}
}

// ============================================================================
// 140 强力护盾（敌方，棱彩）
// 原文：回合结束时，若你的护甲大于等于16，将其修改至15点。
// 玩家侧回合结束后（AfterSideTurnEnd，和 RzdiyHex139Rune 同钩子位置）：
// 每名护甲 >= 16 的存活玩家护甲直接改到 15（LoseBlockInternal，和 139 的 GainBlockInternal 对称）。
// round147：加 IsLeadInstance 守卫（多敌人各带一份 140 时只让存活最小 CombatId 执行一次）；另 139 在同场时让位给 140。
// ============================================================================

public sealed class RzdiyHex140EnemyPower : PowerModel
{
	private const int Threshold = 16;
	private const int ClampedBlock = 15;

	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override bool IsVisibleInternal => false;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => Array.Empty<IHoverTip>(); // 文本严格对齐 H：不显示额外悬浮提示

	public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side != CombatSide.Player || Owner.IsDead || !RzdiyEnemyHexShared.IsLeadInstance<RzdiyHex140EnemyPower>(this))
		{
			return Task.CompletedTask;
		}

		ICombatState? combatState = Owner.CombatState;
		if (combatState == null)
		{
			return Task.CompletedTask;
		}

		foreach (Player player in RzdiyEnemyHexShared.GetAlivePlayers(combatState))
		{
			Creature creature = player.Creature;
			int block = creature.Block;
			if (block < Threshold)
			{
				continue;
			}

			creature.LoseBlockInternal(block - ClampedBlock);
		}

		return Task.CompletedTask;
	}
}

// ============================================================================
// 146 能量汲取（敌方，金色）
// 原文：每当敌方造成未被格挡的伤害时，下回合你的能量-1，每回合至多触发两次。
// AfterDamageGiven：该敌人（dealer == Owner）造成 result.UnblockedDamage > 0 的伤害且目标是玩家时，
// 给该玩家施加 1 层 RzdiyHex146EnergyDrainPower（下回合能量重置后 -1，触发后移除自身）。
// 「每回合至多触发两次」按本场战斗的 RoundNumber 记共享账（全场所有敌人共计数）；Amount=2（2/2/2）。
// ============================================================================

public sealed class RzdiyHex146EnemyPower : PowerModel
{
	private sealed class RoundProcState
	{
		internal int Round = -1;
		internal int Count;
	}

	private static readonly ConditionalWeakTable<ICombatState, RoundProcState> RoundProcs = new();

	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override bool IsVisibleInternal => false;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => Array.Empty<IHoverTip>(); // 文本严格对齐 H：不显示额外悬浮提示

	public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
	{
		if (dealer != Owner
			|| result.UnblockedDamage <= 0
			|| target == null
			|| target.Side != CombatSide.Player
			|| target.Player == null)
		{
			return;
		}

		ICombatState? combatState = Owner.CombatState;
		if (combatState == null)
		{
			return;
		}

		RoundProcState state = RoundProcs.GetOrCreateValue(combatState);
		if (state.Round != combatState.RoundNumber)
		{
			state.Round = combatState.RoundNumber;
			state.Count = 0;
		}

		int maxTriggers = Math.Max(1, Amount);
		if (state.Count >= maxTriggers)
		{
			return;
		}

		state.Count++;
		Flash();
		await PowerCmd.Apply<RzdiyHex146EnergyDrainPower>(choiceContext, target, 1m, Owner, null);
	}
}

/// <summary>146 施加给玩家的「下回合能量 -1」：下个玩家回合能量重置后扣除 Amount 点并移除自身。</summary>
public sealed class RzdiyHex146EnergyDrainPower : PowerModel
{
	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override bool IsVisibleInternal => false;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => Array.Empty<IHoverTip>(); // 文本严格对齐 H：不显示额外悬浮提示

	public override async Task AfterEnergyReset(Player player)
	{
		if (player != Owner.Player || Amount <= 0)
		{
			return;
		}

		int amount = Amount;
		await PlayerCmd.LoseEnergy(amount, player);
		await PowerCmd.Remove(this);
	}
}

// ============================================================================
// 120 的「获得」部分与 125/126 的诅咒永恒共用的房间入口钩子。
// 036 已改为 SetMonsterHexesForAct postfix 的「拿到就触发」，不再挂在这里（避免重启房间重复赛牌）。
// ============================================================================

[HarmonyPatch(typeof(Hook), nameof(Hook.AfterRoomEntered), typeof(IRunState), typeof(AbstractRoom))]
internal static class RzdiyEnemy13RoomEnteredHook
{
	[HarmonyPostfix]
	private static void Postfix(IRunState runState, AbstractRoom room)
	{
		try { RzdiyHexEternalKeyword.TryApply(runState); }
		catch (Exception ex) { PackLog.Warn("RzdiyEnemy13", $"125/126 eternal apply failed: {ex.GetType().Name}: {ex.Message}"); }
	}
}

[HarmonyPatch(typeof(Hook), nameof(Hook.AfterRewardTaken), typeof(IRunState), typeof(Player), typeof(Reward))]
internal static class RzdiyEnemy13RewardTakenHook
{
	[HarmonyPostfix]
	private static void Postfix(IRunState runState, Player player, Reward reward)
	{
		try { RzdiyHexEternalKeyword.TryApply(runState); }
		catch (Exception ex) { PackLog.Warn("RzdiyEnemy13", $"125/126 eternal apply failed: {ex.GetType().Name}: {ex.Message}"); }
	}
}

// ============================================================================
// 注册入口：lead 在 ModEntry.RegisterAll 里加一行
//     failures += RzdiyBatchEnemyCatalog.RegisterAll();
// 即可（需在 HextechRunesApi.ApiVersion >= 3 的检查之后、Harmony 补丁枚举之前）。
// ============================================================================

internal static class RzdiyBatchEnemyCatalog
{
	private const string LogTag = "Registration";

	private static bool IsMultiplayerState(IRunState state)
	{
		return state.Players.Count > 1;
	}

	private static bool IsNotFirstAct(IRunState state)
	{
		return state.CurrentActIndex > 0;
	}

	// 2026-12-21 round110：所有玩家角色都是故障机器人时，敌方认知偏差 036 不出现（isAvailable 条件）。
	private static bool IsNotAllDefectPlayers(IRunState state)
	{
		return !state.Players.All(static player => player.Character.Id == ModelDb.GetId<MegaCrit.Sts2.Core.Models.Characters.Defect>());
	}

	private static bool Is036Available(IRunState state)
	{
		return IsNotFirstAct(state) && IsNotAllDefectPlayers(state);
	}

	internal static int RegisterAll()
	{
		int failures = 0;
		// 036 认知偏差（金，一层不出现，且所有玩家角色都是故障机器人时不出现）：上 1/2/3 张获得的牌 → 固有认知偏差。
		TryRegister(ref failures, typeof(RzdiyHex035Rune), typeof(RzdiyHex036EnemyPower), HextechRarityTier.Gold, 1, 2, 3, Is036Available);
		// 042 弱击（银）：敌人给予的虚弱翻倍。
		TryRegister(ref failures, typeof(RzdiyHex041Rune), typeof(RzdiyHex042EnemyPower), HextechRarityTier.Silver, 1, 1, 1);
		// 044 超前消费（彩）：前 2/3/4 个属性锻造器费用翻倍。
		TryRegister(ref failures, typeof(RzdiyHex043Rune), typeof(RzdiyHex044EnemyPower), HextechRarityTier.Prismatic, 2, 3, 4);
		// 048 谁选的硫磺！（金，联机敌方）：回合开始全体敌人 +2 力量，每个因此获得力量的友方使全体再得 0/1/1。
		// amount 编码 1/2/2（Amount - 1 = 0/1/1；0 层档位不会施加 Power）。
		TryRegister(ref failures, typeof(RzdiyHex047Rune), typeof(RzdiyHex048EnemyPower), HextechRarityTier.Gold, 1, 2, 2, IsMultiplayerState);
		// 095 安东尼的怨恨（金）：你删牌会失去 4/8/12 生命。
		TryRegister(ref failures, typeof(RzdiyHex096Rune), typeof(RzdiyHex095EnemyPower), HextechRarityTier.Gold, 4, 8, 12);
		// 120 孤注一掷（金）：回合开始 +25/45/120 格挡，并获得「孤注一掷」。
		TryRegister(ref failures, typeof(RzdiyHex119Rune), typeof(RzdiyHex120EnemyPower), HextechRarityTier.Gold, 25, 45, 120);
		// 121 自动防御（银）：回合结束时若无格挡，获得 5/10/15 格挡。
		TryRegister(ref failures, typeof(RzdiyHex110Rune), typeof(RzdiyHex121EnemyPower), HextechRarityTier.Silver, 5, 10, 15);
		// 124 祸不单行（彩）：生成/获得/抽到状态牌时，随机生成 1/1/2 张状态牌到弃牌堆。
		TryRegister(ref failures, typeof(RzdiyHex124EnemyRune), typeof(RzdiyHex124EnemyPower), HextechRarityTier.Prismatic, 1, 1, 2);
		// 125 痛苦永存（彩）：诅咒和状态牌无法消耗（回手），诅咒牌获得永恒。
		TryRegister(ref failures, typeof(RzdiyHex125EnemyRune), typeof(RzdiyHex125EnemyPower), HextechRarityTier.Prismatic, 1, 1, 1);
		// 126 黑蜡烛（银）：所有诅咒获得永恒。
		TryRegister(ref failures, typeof(RzdiyHex126EnemyRune), typeof(RzdiyHex126EnemyPower), HextechRarityTier.Silver, 1, 1, 1);
		// 128 撵轧（金）：所有敌人获得 50 层残酷（敌方残酷：对易伤目标的攻击伤害 +50%，见 128 补丁）。
		TryRegister(ref failures, typeof(RzdiyHex127Rune), typeof(RzdiyHex128EnemyPower), HextechRarityTier.Gold, 50, 50, 50);
		// 140 强力护盾（彩）：回合结束时若护甲 >= 16，改为 15。
		TryRegister(ref failures, typeof(RzdiyHex140Rune), typeof(RzdiyHex140EnemyPower), HextechRarityTier.Prismatic, 1, 1, 1);
		// 146 能量汲取（金）：敌方造成未被格挡伤害时，下回合玩家能量 -1，每回合至多 2 次（Amount=2 即上限）。
		TryRegister(ref failures, typeof(RzdiyHex145Rune), typeof(RzdiyHex146EnemyPower), HextechRarityTier.Gold, 2, 2, 2);

		PackLog.Info(LogTag, $"Registered 13 RzdiyBatch enemy hexes; {failures} failure(s).");
		return failures;
	}

	private static void TryRegister(
		ref int failures,
		Type displayRelicType,
		Type powerType,
		HextechRarityTier rarity,
		int amountAct1,
		int amountAct2,
		int amountAct3,
		Func<IRunState, bool>? isAvailable = null)
	{
		try
		{
			HextechRunesApi.RegisterEnemyHex(
				displayRelicType,
				powerType,
				rarity,
				amountAct1,
				amountAct2,
				amountAct3,
				assetModId: ModInfo.Id,
				isAvailable: isAvailable);
			PackLog.Info(LogTag, $"Registered RzdiyBatch enemy hex {displayRelicType.Name} -> {powerType.Name} ({rarity}, {amountAct1}/{amountAct2}/{amountAct3}).");
		}
		catch (Exception ex)
		{
			failures++;
			PackLog.Warn(LogTag, $"Failed to register RzdiyBatch enemy hex {displayRelicType.Name}: {ex.GetType().Name}: {ex.Message}");
		}
	}
}
