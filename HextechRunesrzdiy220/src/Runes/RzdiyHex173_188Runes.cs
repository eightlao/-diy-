using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace HextechRunesrzdiy220;

/// <summary>「毒蛇之吻」（静默猎手，银）：每场战斗首次受到有来源的未被格挡伤害时，获得 3 点中毒；你的回合开始时额外获得 1 点能量。</summary>
/// <remarks>
/// 原版毒伤结算也会走 AfterDamageReceived（dealer/cardSource 均为空）；若把它算作首次受伤，
/// 在毒结算中途 +3 毒会提高同一次毒伤后续层的伤害。这里只把有来源（攻击/卡牌自伤/反伤等）的未格挡伤害计为触发，
/// 纯毒伤、无来源扣血与致死一击不触发；目标必须是实际承伤者（Osty/Wuppy 代挡不会误触发）。
/// </remarks>
public sealed class RzdiyHex173Rune : PackHexRune
{
	private bool _triggeredThisCombat;

	public override Task BeforeCombatStart()
	{
		_triggeredThisCombat = false;
		return Task.CompletedTask;
	}

	public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		if (target != Owner.Creature || Owner.Creature.IsDead || !ViperKissRules.ShouldTrigger(_triggeredThisCombat, result.UnblockedDamage, dealer != null || cardSource != null))
		{
			return;
		}

		_triggeredThisCombat = true;
		Flash();
		await PowerCmd.Apply<PoisonPower>(choiceContext, Owner.Creature, ViperKissRules.PoisonAmount, Owner.Creature, null);
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner || Owner.Creature.IsDead)
		{
			return;
		}

		await PlayerCmd.GainEnergy(1m, Owner);
	}
}

/// <summary>「悲伤手风琴」（愚者，银）：战斗开始时选择你的两张手牌变化为悲伤；你的回合开始时额外获得 1 点能量。</summary>
public sealed class RzdiyHex174Rune : PackHexRune
{
	private bool _transformed;

	public override Task BeforeCombatStart()
	{
		_transformed = false;
		return Task.CompletedTask;
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner || Owner.Creature.IsDead)
		{
			return;
		}

		await PlayerCmd.GainEnergy(1m, Owner);

		// 第一回合的 AfterPlayerTurnStart 在起手牌抽完后触发，是“战斗开始时”可选到开局手牌的时机。
		// 只在这一个回合触发：中途获得时本场战斗已经开始过，不补变牌，等下一场战斗开始再结算。
		if (_transformed || player.PlayerCombatState?.TurnNumber != 1 || CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}

		_transformed = true;
		List<CardModel> candidates = PileType.Hand.GetPile(Owner).Cards.Where(static card => card.IsTransformable).ToList();
		if (candidates.Count == 0)
		{
			return;
		}

		IEnumerable<CardModel> selected = await CardSelectCmd.FromHand(
			choiceContext,
			Owner,
			new CardSelectorPrefs(CardSelectorPrefs.TransformSelectionPrompt, 1, Math.Min(2, candidates.Count))
			{
				Cancelable = false,
				RequireManualConfirmation = true
			},
			candidates.Contains,
			this);
		List<CardTransformation> transformations = selected
			.Select(card => CardTransformUpgradeHelper.CreateFixedReplacementTransformation(card, Owner.RunState.CreateCard<Sadness>(Owner)))
			.ToList();
		if (transformations.Count == 0)
		{
			return;
		}

		Flash();
		await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout);
	}
}

/// <summary>「最佳队友」（愚者，金，联机）：你生成喜悦时队友也生成同样的喜悦；你获得拉伸时队友获得一半。</summary>
public sealed class RzdiyHex175Rune : PackHexRune, IMultiplayerOnlyHex
{
	public override async Task AfterCardGeneratedForCombat(CardModel card, Player? creator)
	{
		if (creator != Owner || card is not Joy || Owner.Creature.IsDead)
		{
			return;
		}

		if (Owner.Creature.CombatState is not { } combatState)
		{
			return;
		}

		List<Player> teammates = Owner.RunState.Players.Where(other => other != Owner && other.Creature.IsAlive).ToList();
		if (teammates.Count == 0)
		{
			return;
		}

		Flash();
		foreach (Player teammate in teammates)
		{
			CardModel copy = combatState.CreateCard<Joy>(teammate);
			if (card.IsUpgraded)
			{
				CardCmd.Upgrade(copy, CardPreviewStyle.None);
			}

			await CardPileCmd.Add(copy, PileType.Hand);
		}
	}

	public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
	{
		if (power is not StretchPower || power.Owner != Owner.Creature || amount <= 0m)
		{
			return;
		}

		int share = (int)Math.Floor(amount / 2m);
		if (share <= 0)
		{
			return;
		}

		foreach (Player teammate in Owner.RunState.Players.Where(other => other != Owner && other.Creature.IsAlive))
		{
			await PowerCmd.Apply<StretchPower>(choiceContext, teammate.Creature, share, Owner.Creature, null);
		}
	}
}

/// <summary>「嘹亮号」（愚者，金）：每当你获得全部旋律，移除你的所有旋律，消耗你的所有状态牌（手牌/抽牌堆/弃牌堆，不含已消耗）并移除你身上的所有负面效果。</summary>
public sealed class RzdiyHex176Rune : PackHexRune
{
	private readonly HashSet<(int Turn, int Completion)> _paid = [];
	private CardPlay? _pendingMelodyReset;

	public override Task BeforeCombatStart()
	{
		_paid.Clear();
		_pendingMelodyReset = null;
		return Task.CompletedTask;
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Player != Owner || Owner.Creature.IsDead || Owner.PlayerCombatState is not { } combatState)
		{
			return;
		}

		if (MelodyCmd.AllMelodiesCompletion(cardPlay) is not int completion
			|| !_paid.Add((combatState.TurnNumber, completion)))
		{
			return;
		}

		_pendingMelodyReset = cardPlay;
		Flash();
		// 「消耗你的所有状态牌」按原版 FlakCannon 口径：遍历你的全部战斗牌堆（手牌/抽牌堆/弃牌堆/打出堆），排除已消耗堆。
		foreach (CardModel card in combatState.AllCards.Where(static card => card.Type == CardType.Status && card.Pile?.Type != PileType.Exhaust).ToList())
		{
			await CardCmd.Exhaust(choiceContext, card, causedByEthereal: false, skipVisuals: true);
		}

		foreach (PowerModel power in Owner.Creature.Powers.Where(static power => power.Type == PowerType.Debuff).ToList())
		{
			await PowerCmd.Remove(power);
		}
	}

	/// <summary>
	/// 旋律移除放在 AfterCardPlayedLate：弦外之音、不灭之歌等“获得旋律时”的遗物在常规 AfterCardPlayed 里仍能看到本次获得的全部旋律，
	/// 结算完后再由这里统一清空；本次出牌的完成判定仍用原 CardPlay，不受之后记录的重置影响。
	/// </summary>
	public override Task AfterCardPlayedLate(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (ReferenceEquals(_pendingMelodyReset, cardPlay))
		{
			_pendingMelodyReset = null;
			MelodyCmd.LoseAll(Owner);
		}

		return Task.CompletedTask;
	}
}

/// <summary>「同盟乐曲」（愚者，金，联机）：每次获得旋律时给队友增益；获得全部旋律时队友获得 1 点敏捷。</summary>
public sealed class RzdiyHex177Rune : PackHexRune, IMultiplayerOnlyHex
{
	private readonly HashSet<(int Turn, int Completion)> _paid = [];

	public override Task BeforeCombatStart()
	{
		_paid.Clear();
		return Task.CompletedTask;
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Player != Owner || Owner.Creature.IsDead || Owner.PlayerCombatState is not { } combatState)
		{
			return;
		}

		List<Player> teammates = Owner.RunState.Players.Where(other => other != Owner && other.Creature.IsAlive).ToList();
		if (teammates.Count == 0)
		{
			return;
		}

		if (MelodyCmd.IsFirstPlayOfMelody(cardPlay, CardTag.Wah))
		{
			foreach (Player teammate in teammates)
			{
				await PowerCmd.Apply<StrengthPower>(choiceContext, teammate.Creature, 3m, Owner.Creature, null);
			}
		}

		if (MelodyCmd.IsFirstPlayOfMelody(cardPlay, CardTag.Cho))
		{
			foreach (Player teammate in teammates)
			{
				await CreatureCmd.GainBlock(teammate.Creature, 5m, ValueProp.Unpowered, null);
			}
		}

		if (MelodyCmd.IsFirstPlayOfMelody(cardPlay, CardTag.Ki))
		{
			foreach (Player teammate in teammates)
			{
				await CardPileCmd.Draw(choiceContext, 1m, teammate);
			}
		}

		if (MelodyCmd.AllMelodiesCompletion(cardPlay) is int completion
			&& _paid.Add((combatState.TurnNumber, completion)))
		{
			foreach (Player teammate in teammates)
			{
				await PowerCmd.Apply<DexterityPower>(choiceContext, teammate.Creature, 1m, Owner.Creature, null);
			}
		}
	}
}

/// <summary>「瞄准——」（愚者，金）：每打出一张牌获得 5 点瞄准；回合结束时失去所有瞄准。</summary>
public sealed class RzdiyHex178Rune : PackHexRune
{
	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Player != Owner || Owner.Creature.IsDead)
		{
			return;
		}

		await PowerCmd.Apply<AimPower>(choiceContext, Owner.Creature, 5m, Owner.Creature, null);
	}

	public override async Task BeforeTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side != CombatSide.Player)
		{
			return;
		}

		foreach (AimPower aim in Owner.Creature.GetPowerInstances<AimPower>().ToList())
		{
			await PowerCmd.Remove(aim);
		}
	}
}

/// <summary>「伸展运动」（愚者，银）：你打出的牌费用比上一张高时，获得 2 点拉伸。</summary>
public sealed class RzdiyHex179Rune : PackHexRune
{
	private int? _lastCost;

	public override Task BeforeCombatStart()
	{
		_lastCost = null;
		return Task.CompletedTask;
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Player != Owner || Owner.Creature.IsDead)
		{
			return;
		}

		int cost = cardPlay.Card.EnergyCost.CostsX ? cardPlay.Resources.EnergySpent : cardPlay.Resources.EnergyValue;
		if (_lastCost is int last && cost > last)
		{
			Flash();
			await PowerCmd.Apply<StretchPower>(choiceContext, Owner.Creature, 2m, Owner.Creature, null);
		}

		_lastCost = cost;
	}

	public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player == Owner)
		{
			_lastCost = null;
		}

		return Task.CompletedTask;
	}
}

/// <summary>「递归」（故障机器人，金）：每回合首次使充能球满时，获得一张带消耗的递归+。</summary>
public sealed class RzdiyHex180Rune : PackHexRune
{
	private bool _triggeredThisTurn;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<RzdiyRecursionCard>()
	];

	/// <remarks>
	/// 原版只有 <c>OrbCmd.Channel</c> 向充能球队列加球，并只在成功入队后派发 <c>AfterOrbChanneled</c>；
	/// 激发/触发只移除或结算充能球，加栏位只会让队列更不满，都不会“使充能球满”。
	/// 引导时若队列已满，会先激发最前一颗再补入新球，队列保持满，同样算本次“使满”。
	/// 每回合一次由 <c>EnsureTurnScopedStateCurrent</c> 按持有者回合号清零 + <c>TryConsumeTurnProc</c> 保证。
	/// 边界：原版 BulkUp 调用 <c>OrbCmd.RemoveSlots</c> 缩容后球数可能恰好等于新容量，但该路径不派发充能球钩子，
	/// 这里只按“引导使充能球满”结算；激发/触发只减球或结算，不会使队列变满。
	/// </remarks>
	public override async Task AfterOrbChanneled(PlayerChoiceContext choiceContext, Player player, OrbModel orb)
	{
		if (player != Owner || Owner.Creature.IsDead || Owner.PlayerCombatState is not { OrbQueue: { } queue })
		{
			return;
		}

		EnsureTurnScopedStateCurrent(() => _triggeredThisTurn = false);
		if (!IsOrbQueueFull(queue.Capacity, queue.Orbs.Count) || !TryConsumeTurnProc(ref _triggeredThisTurn))
		{
			return;
		}

		Flash();
		CardModel card = Owner.Creature.CombatState!.CreateCard<RzdiyRecursionCard>(Owner);
		card.AddKeyword(CardKeyword.Exhaust);
		CardCmd.Upgrade(card, CardPreviewStyle.None);
		await CardPileCmd.Add(card, PileType.Hand);
	}

	/// <summary>充能球栏位已满：有栏位（容量 &gt; 0）且球数达到或超过容量。</summary>
	internal static bool IsOrbQueueFull(int capacity, int orbCount)
	{
		return capacity > 0 && orbCount >= capacity;
	}
}

/// <summary>「裂变」（故障机器人，银）：拾起时获得一张裂变。</summary>
public sealed class RzdiyHex181Rune : PackHexRune
{
	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<RzdiyFissionCard>()
	];

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<RzdiyFissionCard>(1);
	}
}

/// <summary>「燔祭」（铁甲战士，银）：拾起时获得一张燔祭。</summary>
public sealed class RzdiyHex182Rune : PackHexRune
{
	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<RzdiyImmolateCard>()
	];

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<RzdiyImmolateCard>(1);
	}
}

/// <summary>「幻影杀手」（通用，银）：拾起时获得一张幻影杀手。</summary>
public sealed class RzdiyHex183Rune : PackHexRune
{
	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<RzdiyPhantomKillerCard>()
	];

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<RzdiyPhantomKillerCard>(1);
	}
}

/// <summary>「搜寻」（通用，银）：拾起时获得一张搜寻。</summary>
public sealed class RzdiyHex184Rune : PackHexRune
{
	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<RzdiySeekCard>()
	];

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<RzdiySeekCard>(1);
	}
}

/// <summary>「同生共死」（联机，彩）：回合开始时，若仍有玩家存活，将所有死亡的玩家以生命上限 25% 的生命复活。</summary>
public sealed class RzdiyHex187Rune : PackHexRune, IMultiplayerOnlyHex
{
	// 在敌方回合结束、切回玩家方之前复活（HextechRelicBase.AfterTurnEnd 虚方法）。
	// 这样所有复活者会在下一次玩家方 StartTurn 之前就位：正常重置能量、抽 5 张牌，并完整吃到
	// BeforeSideTurnStart/AfterPlayerTurnStart 等回合开始 Hook；也修复了旧实现挂在 AfterPlayerTurnStart
	// 时，死亡玩家已被 SetupPlayerTurn 跳过、是否补抽牌/补能量取决于玩家顺序的问题。
	// 战斗已结束（敌人全灭）时不触发；持有者全死时由下方兜底补丁处理。
	public override async Task AfterTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (!SharedLifeReviveRules.ShouldReviveAtSideEnd(side))
		{
			return;
		}

		await ReviveDeadPlayersAsync(Owner.RunState, this);
	}

	// 玩家死亡时原版 HandlePlayerDeath → RemoveDeadPlayerCardsFromCombat 会把其战斗牌全移除；
	// 复活后如果没有牌就什么也做不了 → 按原版战斗开始的方式把牌组重新克隆进抽牌堆。
	// AddInternal 只发 CardAdded/ContentsChanged，不发 CardAddFinished；NCombatCardPile 的抽牌堆计数
	// 依赖 CardAddFinished，不补发会一直停在 0（直到首张抽牌才被修正）。每张补发一次，计数与牌数一致。
	private static int RestoreCombatCardsIfEmpty(Player player)
	{
		if (!player.Creature.IsAlive || player.PlayerCombatState is not { } combatCards || player.Creature.CombatState is not { } combatState)
		{
			return 0;
		}

		int remaining = combatCards.Hand.Cards.Count + combatCards.DrawPile.Cards.Count + combatCards.DiscardPile.Cards.Count
			+ combatCards.ExhaustPile.Cards.Count + combatCards.PlayPile.Cards.Count;
		if (remaining > 0)
		{
			PackLog.Warn("RzdiyHex187", $"revive found {remaining} residual combat card(s) for player {player.NetId}; deck restore skipped.");
			return 0;
		}

		if (player.Deck.Cards.Count == 0)
		{
			return 0;
		}

		player.PopulateCombatState(player.RunState.Rng.Shuffle, combatState);
		int restored = combatCards.DrawPile.Cards.Count;
		for (int i = 0; i < restored; i++)
		{
			combatCards.DrawPile.InvokeCardAddFinished();
		}

		return restored;
	}

	// 原版 CreatureCmd.Kill 对死亡玩家调用 OrbQueue.Clear()，会把充能球栏位上限也归零；
	// 玩家复活后若不管，故障机器人等球位角色会永久 0 栏位。死亡时球本身已被清空，这里按战斗初始的基础
	// 栏位数恢复（不含死前临时/卡牌/药水增加的额外栏位），并清掉死亡时残留在 UI 上的旧球位节点。
	private static async Task<int> RestoreOrbCapacityAsync(Player player)
	{
		if (!player.Creature.IsAlive || player.PlayerCombatState is not { } combatCards)
		{
			return 0;
		}

		int currentCapacity = combatCards.OrbQueue.Capacity;
		if (currentCapacity == 0)
		{
			NCombatRoom.Instance?.GetCreatureNode(player.Creature)?.OrbManager?.ClearOrbs();
		}

		int missing = SharedLifeReviveRules.MissingBaseOrbCapacity(player.BaseOrbSlotCount, currentCapacity);
		if (missing <= 0)
		{
			return 0;
		}

		await OrbCmd.AddSlots(player, missing);
		return missing;
	}
	internal static async Task ReviveDeadPlayersAsync(IRunState runState, RzdiyHex187Rune? notifier = null)
	{
		// 敌方全灭 / 战斗已在收尾时，交由原版 ReviveBeforeCombatEnd 以 1 点生命处理，不抢在战斗结束前按 25% 复活。
		if (CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}

		List<Player> players = runState.Players.ToList();
		if (!SharedLifeReviveRules.ShouldAttemptRevive(
			hasHolder: true,
			anyPlayerAlive: players.Any(static p => p.Creature.IsAlive),
			anyDeadPlayer: players.Any(static p => p.Creature.IsDead)))
		{
			return;
		}

		foreach (Player dead in players.Where(static p => p.Creature.IsDead).ToList())
		{
			await ReviveOneAsync(dead, notifier);
		}
	}

	private static async Task ReviveOneAsync(Player dead, RzdiyHex187Rune? notifier)
	{
		if (!dead.Creature.IsDead)
		{
			return;
		}

		if (notifier != null)
		{
			try
			{
				notifier.Flash([dead.Creature]);
			}
			catch (Exception ex)
			{
				PackLog.Warn("RzdiyHex187", $"同生共死 flash failed for player {dead.NetId}: {ex.GetType().Name}: {ex.Message}");
			}
		}

		try
		{
			// 死亡本身不清格挡；下一次玩家回合虽然通常会清格挡，但可能被保留格挡效果阻止或跳过。
			// 复活者不应带着生前的格挡回来，这里统一清空。
			dead.Creature.LoseBlockInternal(dead.Creature.Block);
			// 外部效果可能把死亡玩家的最大生命降为 0（如某些模组的最大生命效果）；Heal 会被 MaxHp 截成 0，
			// 永远无法复活，导致回合结束复活/战斗结算卡死。先把上限恢复到至少 1，再按现有 25% 规则治疗。
			if (dead.Creature.MaxHp <= 0)
			{
				int restoredMaxHp = SharedLifeReviveRules.RevivableMaxHp(dead.Creature.MaxHp);
				PackLog.Warn("RzdiyHex187", $"player {dead.NetId} had max HP {dead.Creature.MaxHp} while dead; restoring max HP to {restoredMaxHp} before revive.");
				await CreatureCmd.SetMaxHp(dead.Creature, restoredMaxHp);
			}

			await CreatureCmd.Heal(dead.Creature, SharedLifeReviveRules.ReviveHp(dead.Creature.MaxHp));
		}
		catch (Exception ex)
		{
			PackLog.Warn("RzdiyHex187", $"同生共死 revive failed for player {dead.NetId}: {ex.GetType().Name}: {ex.Message}");
		}

		if (!dead.Creature.IsAlive)
		{
			return;
		}

		int restored = 0;
		try
		{
			restored = RestoreCombatCardsIfEmpty(dead);
		}
		catch (Exception ex)
		{
			PackLog.Warn("RzdiyHex187", $"同生共死 card restore failed for player {dead.NetId}: {ex.GetType().Name}: {ex.Message}");
		}

		int orbSlotsRestored = 0;
		try
		{
			orbSlotsRestored = await RestoreOrbCapacityAsync(dead);
		}
		catch (Exception ex)
		{
			PackLog.Warn("RzdiyHex187", $"同生共死 orb slot restore failed for player {dead.NetId}: {ex.GetType().Name}: {ex.Message}");
		}

		PackLog.Info("RzdiyHex187", $"revived player {dead.NetId} at {dead.Creature.CurrentHp}/{dead.Creature.MaxHp} HP; restored {restored} combat card(s), {orbSlotsRestored} base orb slot(s).");
	}

	// 持有者自己死了 → 其遗物随玩家被 DeactivateHooks 不再进 Hook 监听，自己的 AfterTurnEnd 不会触发。
	// 只要仍有人持有这枚海克斯，就在敌方回合结束的 Hook 全部跑完后兜底：持有者全死时由这里复活；
	// 存活持有者的 Hook 因异常/其它模组干扰未完成时也由这里补一次（已复活者不会重复治疗）。
	[HarmonyPatch(typeof(Hook), nameof(Hook.AfterSideTurnEnd), typeof(ICombatState), typeof(CombatSide), typeof(IEnumerable<Creature>))]
	[PackPatch("rune.rzdiy-187.revive-owner-dead", "同生共死：持有者已死时仍触发")]
	private static class OwnerDeadRevivePatch
	{
		[HarmonyPostfix]
		private static void Postfix(ICombatState combatState, CombatSide side, ref Task __result)
		{
			if (SharedLifeReviveRules.ShouldReviveAtSideEnd(side))
			{
				__result = AfterAsync(__result, combatState);
			}
		}

		private static async Task AfterAsync(Task original, ICombatState combatState)
		{
			await original;
			try
			{
				IRunState runState = combatState.RunState;
				List<Player> players = runState.Players.ToList();
				bool anyOwner = players.Any(static p => p.Relics.Any(static r => r is RzdiyHex187Rune));
				if (!SharedLifeReviveRules.ShouldAttemptRevive(
					hasHolder: anyOwner,
					anyPlayerAlive: players.Any(static p => p.Creature.IsAlive),
					anyDeadPlayer: players.Any(static p => p.Creature.IsDead)))
				{
					return;
				}

				await ReviveDeadPlayersAsync(runState);
			}
			catch (Exception ex)
			{
				PackLog.Warn("RzdiyHex187", $"同生共死 fallback revive failed: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}
}

/// <summary>「五重战神」（通用，金）：战斗开始时，从七种效果中随机获得一种，再重复 5 次。</summary>
public sealed class RzdiyHex188Rune : PackHexRune
{
	public override async Task BeforeCombatStart()
	{
		int applied = 0;
		try
		{
			for (int i = 0; i < 6; i++)
			{
				int pick = HextechStableRandom.Index(
					(RunState)Owner.RunState, 7, "rzdiy-188-wargod", HextechStableRandom.PlayerKey(Owner), i.ToString());
				try
				{
					await ApplyPick(pick);
					applied++;
				}
				catch (Exception ex)
				{
					// 单个效果施加失败不阻断其余五次随机（选择序列仍由同一稳定随机决定）。
					PackLog.Warn("RzdiyHex188", $"五重战神 pick {i} (effect {pick}) apply failed: {ex.GetType().Name}: {ex.Message}");
				}
			}
		}
		catch (Exception ex)
		{
			PackLog.Warn("RzdiyHex188", $"五重战神 apply failed: {ex.GetType().Name}: {ex.Message}");
		}

		// 能力施加的图标/文字动画约持续 1.25 秒（NPowerAppliedVfx）。先留出完整播放时间，再让首回合的
		// 残暴/研习/虚空之唤/倦怠等 buff 开始结算；CombatBegan 之后本体还会再等 0.5s（快速）/1s（标准）才进首回合。
		if (RzdiyWargodRules.ShouldWaitForAnimation(applied > 0) && Owner.Creature.IsAlive)
		{
			try
			{
				PackLog.Info("RzdiyHex188", $"五重战神：已施加 {applied} 项能力，等待动画 {RzdiyWargodRules.AnimationSettleFastSeconds:0.0}/{RzdiyWargodRules.AnimationSettleStandardSeconds:0.0}s 后再进入首回合结算");
				await Cmd.CustomScaledWait(RzdiyWargodRules.AnimationSettleFastSeconds, RzdiyWargodRules.AnimationSettleStandardSeconds);
			}
			catch (Exception ex)
			{
				// 动画等待不能影响战斗继续开始（例如战斗在等待期间结束）。
				PackLog.Warn("RzdiyHex188", $"五重战神 animation settle wait failed: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}

	private async Task ApplyPick(int pick)
	{
		PlayerChoiceContext context = new ThrowingPlayerChoiceContext();
		switch (pick)
		{
			case 0:
				await PowerCmd.Apply<RzdiyBrutalityPower>(context, Owner.Creature, 1m, Owner.Creature, null);
				break;
			case 1:
				await PowerCmd.Apply<AggressionPower>(context, Owner.Creature, 1m, Owner.Creature, null);
				break;
			case 2:
				await PowerCmd.Apply<RzdiyStudyPower>(context, Owner.Creature, 1m, Owner.Creature, null);
				break;
			case 3:
				await PowerCmd.Apply<ToolsOfTheTradePower>(context, Owner.Creature, 1m, Owner.Creature, null);
				break;
			case 4:
				await PowerCmd.Apply<MachineLearningPower>(context, Owner.Creature, 1m, Owner.Creature, null);
				break;
			case 5:
				await PowerCmd.Apply<CallOfTheVoidPower>(context, Owner.Creature, 1m, Owner.Creature, null);
				break;
			default:
				// 原版 EnnuiPower 的「塞悲伤」数量存在 DynamicVars.Cards 里；直接施加能力不会像原版 Ennui 卡那样
				// 自动调用 IncrementSadnessAmount()，漏掉就会每回合只多抽牌、不塞悲伤。重复抽到倦怠时每层都加 1 张。
				EnnuiPower? ennui = await PowerCmd.Apply<EnnuiPower>(context, Owner.Creature, 1m, Owner.Creature, null);
				ennui?.IncrementSadnessAmount();
				break;
		}
	}
}
