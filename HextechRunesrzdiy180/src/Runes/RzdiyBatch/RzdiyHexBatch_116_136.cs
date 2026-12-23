using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Entities.FoolArrows;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Saves;

namespace HextechRunes;

/// <summary>使用药水后50%立刻生成一瓶药水</summary>
public sealed partial class RzdiyHex123Rune : RzdiyHexBatchRune
{
	private const int PotionChancePercent = 50;
	private int _potionUses;

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedRzdiy123PotionUses
	{
		get => _potionUses;
		set => _potionUses = Math.Max(0, value);
	}

	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task AfterPotionUsed(PotionModel potion, Creature? target)
	{
		if (potion.Owner != Owner || Owner.Creature.IsDead || !Owner.HasOpenPotionSlots)
		{
			return;
		}

		int ordinal = _potionUses;
		_potionUses++;
		RunState runState = (RunState)Owner.RunState;
		if (!HextechStableRandom.PercentChance(runState, PotionChancePercent, "rzdiy-123-potion", HextechStableRandom.PlayerKey(Owner), ordinal.ToString()))
		{
			return;
		}

		bool inCombat = Owner.Creature.CombatState != null && CombatManager.Instance.IsInProgress;
		List<PotionModel> pool = PotionFactory.GetPotionOptions(Owner)
			.Where(p => !inCombat || p.CanBeGeneratedInCombat)
			.ToList();
		if (pool.Count == 0)
		{
			return;
		}

		PotionModel picked = HextechStableRandom.Pick(
			pool,
			runState,
			HextechStableRandom.PotionKey,
			"rzdiy-123-roll",
			HextechStableRandom.PlayerKey(Owner),
			ordinal.ToString());
		Flash();
		await PotionCmd.TryToProcure(picked.ToMutable(), Owner);
	}
}

/// <summary>所有人每攻击一次持有易伤的敌人，其本回合失去两点力量</summary>
public sealed partial class RzdiyHex127Rune : RzdiyHexBatchRune
{
	private const decimal StrengthLoss = 2m;

	protected override bool IsRoleAllowed(Player player) => IsNetworkMultiplayer();

	public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
	{
		if (Owner.Creature.IsDead
			|| target == null
			|| target.Side != CombatSide.Enemy
			|| dealer?.Side != CombatSide.Player
			|| !props.IsPoweredAttack()
			|| target.GetPowerAmount<VulnerablePower>() <= 0)
		{
			return;
		}

		Flash([target]);
		await PowerCmd.Apply<RzdiyHex127TemporaryStrengthPower>(choiceContext, target, StrengthLoss, Owner.Creature, null);
	}
}

/// <summary>将一张散热片加入牌组（能耗减一，括号内容不显示）</summary>
public sealed partial class RzdiyHex129Rune : RzdiyHexBatchRune
{
	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<RzdiyHex129Card>()
	];

	public override bool HasUponPickupEffect => true;

	protected override bool IsRoleAllowed(Player player) => IsDefectPlayer(player);

	public override async Task AfterObtained()
	{
		Flash();
		// 一比一复刻塔一 Heatsink，按原描述把 1 费降为 0 费后加入牌组（卡牌本体见 Extra_group6.cs）。
		await AddCardCopiesToDeckOrHand<RzdiyHex129Card>(1);
	}
}

/// <summary>你的所有牌在被消耗时会再打出一次</summary>
public sealed partial class RzdiyHex130Rune : RzdiyHexBatchRune
{
	// 记录正在因本海克斯而重打的牌，防止它再次被消耗后无限递归；外层结束后移除，下一次独立消耗仍可触发。
	private readonly HashSet<CardModel> _replayingCards = new(ReferenceEqualityComparer.Instance);

	protected override bool IsRoleAllowed(Player player) => IsNecrobinderPlayer(player);

	public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
	{
		if (card.Owner != Owner
			|| Owner.Creature.IsDead
			|| CombatManager.Instance.IsOverOrEnding
			|| Owner.Creature.CombatState == null
			|| !_replayingCards.Add(card))
		{
			return;
		}

		try
		{
			// 原版卡牌在消耗后仍保留 CurrentTarget；若已死亡则交给 AutoPlay 重新随机选目标。
			Creature? target = card.CurrentTarget is { IsDead: false } currentTarget ? currentTarget : null;
			Flash();
			await CardCmd.AutoPlay(choiceContext, card, target, AutoPlayType.Default, skipXCapture: false, skipCardPileVisuals: true);
		}
		finally
		{
			_replayingCards.Remove(card);
		}
	}
}

/// <summary>你的所有基础牌获得奇巧</summary>
public sealed partial class RzdiyHex131Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => IsSilentPlayer(player);

	public override async Task AfterObtained()
	{
		List<CardModel> basics = Owner.Deck.Cards
			.Where(static card => card.Rarity == CardRarity.Basic && !card.Keywords.Contains(CardKeyword.Sly))
			.ToList();
		if (basics.Count == 0)
		{
			return;
		}

		Flash();
		foreach (CardModel card in basics)
		{
			CardCmd.ApplyKeyword(card, CardKeyword.Sly);
		}
		await Task.CompletedTask;
	}

	public override Task AfterCardEnteredCombat(CardModel card)
	{
		if (card.Owner == Owner && card.Rarity == CardRarity.Basic && !card.Keywords.Contains(CardKeyword.Sly))
		{
			card.AddKeyword(CardKeyword.Sly);
		}

		return Task.CompletedTask;
	}

	public override bool TryModifyKeywordsInCombat(CardModel card, ISet<CardKeyword> keywords)
	{
		if (card.Owner != Owner || card.Rarity != CardRarity.Basic)
		{
			return false;
		}

		return keywords.Add(CardKeyword.Sly);
	}
}

/// <summary>生成灵魂时，有55%使其变为灵魂+</summary>
public sealed partial class RzdiyHex132Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Soul>()
	];
	private const int UpgradeChancePercent = 55;
	private int _soulRolls;

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedRzdiy132SoulRolls
	{
		get => _soulRolls;
		set => _soulRolls = Math.Max(0, value);
	}

	protected override bool IsRoleAllowed(Player player) => IsNecrobinderPlayer(player);

	public override Task AfterCardGeneratedForCombat(CardModel card, Player? creator)
	{
		// 和 040 同一坑：AfterCardGeneratedForCombat 对敌方塞牌会以 creator=null 触发；只处理你自己生成的 Soul。
		if (creator != Owner
			|| card.Owner != Owner
			|| card is not Soul soul
			|| soul.IsUpgraded
			|| Owner.Creature.IsDead
			|| CombatManager.Instance.IsOverOrEnding)
		{
			return Task.CompletedTask;
		}

		int ordinal = _soulRolls;
		_soulRolls++;
		bool upgrade = HextechStableRandom.PercentChance(
			(RunState)Owner.RunState,
			UpgradeChancePercent,
			"rzdiy-132-soul",
			HextechStableRandom.PlayerKey(Owner),
			Owner.Creature.CombatState?.RoundNumber.ToString() ?? "0",
			ordinal.ToString());
		if (!upgrade)
		{
			return Task.CompletedTask;
		}

		Flash();
		CardCmd.Upgrade(soul, CardPreviewStyle.None);
		return Task.CompletedTask;
	}
}

/// <summary>回合结束时对所有单位造成15点伤害，再给予所有单位25点格挡</summary>
public sealed partial class RzdiyHex133Rune : RzdiyHexBatchRune
{
	private const decimal DamageAmount = 15m;
	private const decimal BlockAmount = 25m;

	protected override bool IsRoleAllowed(Player player) => IsNetworkMultiplayer();

	public override async Task AfterTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side != Owner.Creature.Side || Owner.Creature.IsDead)
		{
			return;
		}

		HextechCombatState? combatState = Owner.Creature.CombatState;
		if (combatState == null || CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}

		// 2026-12-21：描述由“对所有人”改“对所有单位”→目标改为战斗中的全部存活 Creature
		// （所有玩家、敌人、宠物/召唤物如 Osty/GasBomb）。按 Side→NetId→CombatId 固定顺序，
		// 所有客户端对同一目标列表执行同一 group damage/block，保持联机同步。
		List<Creature> targets = combatState.Creatures
			.Where(static creature => creature != null && !creature.IsDead)
			.OrderBy(static creature => creature.Side)
			.ThenBy(static creature => creature.IsPlayer ? creature.Player.NetId : 0UL)
			.ThenBy(static creature => creature.CombatId ?? uint.MaxValue)
			.ToList();
		if (targets.Count == 0)
		{
			return;
		}

		Flash(targets);
		// 对所有单位：伤害可被格挡，先造成伤害再给格挡。
		await HextechGameApiCompat.Damage(choiceContext, targets, DamageAmount, ValueProp.Unpowered, Owner.Creature, null);
		if (CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}

		foreach (Creature unit in targets)
		{
			if (unit == null || unit.IsDead)
			{
				continue;
			}

			try
			{
				await CreatureCmd.GainBlock(unit, BlockAmount, ValueProp.Unpowered, null);
			}
			catch (Exception ex)
			{
				HextechLog.Warn("RzdiyHex133", $"all-unit block failed: source={Owner.NetId} target={unit.CombatId} amount={BlockAmount} error={ex.GetType().Name}: {ex.Message}");
			}
		}
	}
}

/// <summary>你每丢弃一张牌，丢弃牌堆顶的一张牌，以此法丢弃的奇巧牌会打出</summary>
public sealed partial class RzdiyHex134Rune : RzdiyHexBatchRune
{
	private bool _discardingTopCard;

	protected override bool IsRoleAllowed(Player player) => IsSilentPlayer(player);

	public override async Task AfterCardDiscarded(PlayerChoiceContext choiceContext, CardModel card)
	{
		if (_discardingTopCard
			|| card.Owner != Owner
			|| Owner.Creature.IsDead
			|| CombatManager.Instance.IsOverOrEnding
			|| Owner.Creature.CombatState == null)
		{
			return;
		}

		// 本效果自身造成的弃牌不再反向触发本符文，避免无限连锁；其余所有弃牌都各触发一次。
		_discardingTopCard = true;
		try
		{
			await CardPileCmd.ShuffleIfNecessary(choiceContext, Owner);
			CardModel? topCard = PileType.Draw.GetPile(Owner).Cards.FirstOrDefault();
			if (topCard == null)
			{
				return;
			}

			Flash();
			await CardCmd.Discard(choiceContext, topCard);
			// 新版：以此法丢弃的奇巧牌会打出。官方 Sly 的自动打出只收集“从手牌弃掉”的牌，
			// 从抽牌堆顶弃掉的牌不在其 slyCards 列表里，所以这里显式补一次 SlyDiscard 自动打出。
			if (topCard.IsSlyThisTurn && topCard.Pile?.Type == PileType.Discard)
			{
				await CardCmd.AutoPlay(choiceContext, topCard, null, AutoPlayType.SlyDiscard);
			}
		}
		finally
		{
			_discardingTopCard = false;
		}
	}
}

/// <summary>获得一张斋戒（能耗减一，括号内容不显示）</summary>
public sealed partial class RzdiyHex135Rune : RzdiyHexBatchRune
{
	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<RzdiyHex135Card>()
	];

	public override bool HasUponPickupEffect => true;

	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task AfterObtained()
	{
		Flash();
		// 一比一复刻塔一 Fasting（卡牌本体见 Extra_group6.cs）。
		await AddCardCopiesToDeckOrHand<RzdiyHex135Card>(1);
	}
}

/// <summary>当你持有易伤时，获得的40%伤害减免</summary>
public sealed partial class RzdiyHex136Rune : RzdiyHexBatchRune
{
	private const decimal VulnerableDamageMultiplier = 0.6m;

	protected override bool IsRoleAllowed(Player player) => IsIroncladPlayer(player);

	public override decimal ModifyDamageMultiplicativeCompat(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		if (amount <= 0m || target != Owner.Creature)
		{
			return 1m;
		}

		return Owner.Creature.GetPowerAmount<VulnerablePower>() > 0 ? VulnerableDamageMultiplier : 1m;
	}
}

/// <summary>每当你获得易伤时，将同等层数的易伤给予所有敌人，并获得100层残酷</summary>
public sealed partial class RzdiyHex137Rune : RzdiyHexBatchRune
{
	private const decimal CrueltyAmount = 100m;

	protected override bool IsRoleAllowed(Player player) => IsIroncladPlayer(player);

	public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
	{
		if (Owner.Creature.IsDead
			|| amount <= 0m
			|| power is not VulnerablePower
			|| power.Owner != Owner.Creature)
		{
			return;
		}

		HextechCombatState? combatState = Owner.Creature.CombatState;
		if (combatState == null)
		{
			return;
		}

		Flash();
		foreach (Creature enemy in combatState.Enemies.Where(static enemy => !enemy.IsDead).ToList())
		{
			await PowerCmd.Apply<VulnerablePower>(choiceContext, enemy, amount, Owner.Creature, null);
		}

		await PowerCmd.Apply<CrueltyPower>(choiceContext, Owner.Creature, CrueltyAmount, Owner.Creature, null);
	}
}

/// <summary>战斗开始时给予自己99层易伤，你获得100%伤害加成</summary>
public sealed partial class RzdiyHex138Rune : RzdiyHexBatchRune
{
	private const decimal SelfVulnerableAmount = 99m;
	private const decimal DamageBonusMultiplier = 2m;

	protected override bool IsRoleAllowed(Player player) => IsIroncladPlayer(player);

	public override async Task BeforeCombatStart()
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		Flash();
		VulnerablePower? vulnerable = await PowerCmd.Apply<VulnerablePower>(Owner.Creature, SelfVulnerableAmount, Owner.Creature, null);
		if (vulnerable != null)
		{
			vulnerable.SkipNextDurationTick = false;
		}
	}

	public override decimal ModifyDamageMultiplicativeCompat(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		if (amount <= 0m || !IsDamageFromOwnerToEnemyOrPreview(target, dealer, cardSource))
		{
			return 1m;
		}

		return DamageBonusMultiplier;
	}
}

/// <summary>回合结束时，若你的护甲不足16，将其修改至16点</summary>
public sealed partial class RzdiyHex139Rune : RzdiyHexBatchRune
{
	private const int MinimumBlock = 16;

	protected override bool IsRoleAllowed(Player player) => true;

	public override Task AfterTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side != Owner.Creature.Side || Owner.Creature.IsDead)
		{
			return Task.CompletedTask;
		}

		// round147：敌方 140「强力护盾」同时在场时固定由 140 接管（≥16→15），139 不再先补16再被压回15。
		// 消除对 AfterSideTurnEnd 监听器顺序的隐式依赖（两人同时持有时的一次结算结果必须全局一致）。
		if (RzdiyHexShieldCompat.EnemyShield140Active(Owner.Creature.CombatState))
		{
			return Task.CompletedTask;
		}

		int block = Owner.Creature.Block;
		if (block >= MinimumBlock)
		{
			return Task.CompletedTask;
		}

		Flash([Owner.Creature]);
		// “修改至16点”按直接补足到 16 处理（不走会再被格挡加成修正的 GainBlock）。
		Owner.Creature.GainBlockInternal(MinimumBlock - block);
		return Task.CompletedTask;
	}
}

/// <summary>敌方 140 强力护盾专用展示遗物：只用于敌方海克斯 140 的标题/图标预览（非玩家符文）。</summary>
public sealed partial class RzdiyHex140Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => false;
}

/// <summary>回合开始时，选择一张手牌，其变化为小刀+</summary>
public sealed partial class RzdiyHex141Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Shiv>(upgrade: true)
	];
	protected override bool IsRoleAllowed(Player player) => IsSilentPlayer(player);

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner
			|| Owner.Creature.IsDead
			|| CombatManager.Instance.IsOverOrEnding
			|| Owner.Creature.CombatState is not HextechCombatState combatState
			|| PileType.Hand.GetPile(Owner).Cards.Count == 0)
		{
			return;
		}

		IEnumerable<CardModel> selected = await CardSelectCmd.FromHand(
			choiceContext,
			Owner,
			new CardSelectorPrefs(CardSelectorPrefs.TransformSelectionPrompt, 1),
			static card => card.IsTransformable,
			this);
		CardModel? chosen = selected.FirstOrDefault();
		if (chosen == null)
		{
			return;
		}

		CardModel shiv = combatState.CreateCard<Shiv>(Owner);
		CardCmd.Upgrade(shiv, CardPreviewStyle.None);
		Flash();
		await CardCmd.Transform(chosen, shiv);
	}
}

/// <summary>每当你打出一张小刀，获得一点精准</summary>
public sealed partial class RzdiyHex142Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Shiv>()
	];
	protected override bool IsRoleAllowed(Player player) => IsSilentPlayer(player);

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (Owner.Creature.IsDead
			|| cardPlay.Card.Owner != Owner
			|| !HextechKnifeHelper.IsShivLike(cardPlay.Card, Owner))
		{
			return;
		}

		Flash();
		await PowerCmd.Apply<AccuracyPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, null);
	}
}

/// <summary>你的刀刃陷阱能耗减一，每当你打出三张小刀，无论何处，将刀刃陷阱置入你的手牌（小刀通“小刀”，“小刀+），获得一张刀刃陷阱</summary>
public sealed partial class RzdiyHex143Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<KnifeTrap>(),
		HoverTipFactory.FromCard<Shiv>()
	];
	private const int ShivsPerTrap = 3;
	private int _countedTraps;

	public override bool HasUponPickupEffect => true;

	protected override bool IsRoleAllowed(Player player) => IsSilentPlayer(player);

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<KnifeTrap>(1);
	}

	public override Task BeforeCombatStart()
	{
		_countedTraps = 0;
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_countedTraps = 0;
		return Task.CompletedTask;
	}

	public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
	{
		modifiedCost = originalCost;
		if (card.Owner != Owner || card is not KnifeTrap || originalCost <= 0m)
		{
			return false;
		}

		modifiedCost = Math.Max(0m, originalCost - 1m);
		return modifiedCost != originalCost;
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (Owner.Creature.IsDead
			|| cardPlay.Card.Owner != Owner
			|| !HextechKnifeHelper.IsShivLike(cardPlay.Card, Owner)
			|| Owner.Creature.CombatState is not HextechCombatState combatState)
		{
			return;
		}

		int playedShivs = HextechCombatHistoryHelper.CountOwnedCardsPlayed(Owner, card => HextechKnifeHelper.IsShivLike(card, Owner));
		int earnedTraps = playedShivs / ShivsPerTrap;
		int gained = earnedTraps - _countedTraps;
		if (gained <= 0)
		{
			return;
		}

		_countedTraps = earnedTraps;
		for (int i = 0; i < gained; i++)
		{
			CardModel trap = combatState.CreateCard<KnifeTrap>(Owner);
			await HextechCardGeneration.AddGeneratedCardToCombat(trap, PileType.Hand, addedByPlayer: true);
			Flash();
		}
	}
}

/// <summary>瓦皮只会吸收你未被格挡的伤害，获得一个50血的瓦皮，若已持有则使瓦皮生命上限+50</summary>
public sealed partial class RzdiyHex144Rune : RzdiyHexBatchRune
{
	private const int WuppyHp = 50;

	public override bool HasUponPickupEffect => true;

	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task AfterObtained()
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		Wuppy? owned = Owner.GetRelic<Wuppy>();
		if (owned == null)
		{
			Flash();
			Wuppy wuppy = (Wuppy)ModelDb.Relic<Wuppy>().ToMutable();
			wuppy.MaxHp = WuppyHp;
			await RelicCmd.Obtain(wuppy, Owner);
			return;
		}

		// 已持有：只加生命上限；战斗中的瓦皮实体同步加上限。
		owned.MaxHp += WuppyHp;
		if (owned.CombatWuppy is { } pet )
		{
			pet.SetMaxHpInternal(pet.MaxHp + WuppyHp);
		}
	}

	public override Creature ModifyUnblockedDamageTarget(Creature target, decimal amount, ValueProp props, Creature? dealer)
	{
		if (target != Owner.Creature
			|| Owner.Creature.IsDead
			|| amount <= 0m
			|| !props.IsPoweredAttack())
		{
			return target;
		}

		Wuppy? wuppy = Owner.GetRelic<Wuppy>();
		if (wuppy?.CombatWuppy is not { } pet || pet.IsDead)
		{
			return target;
		}

		return pet;
	}

	// 原版 WuppysLoyaltyPower 在“格挡前”重定向全部攻击伤害；本海克斯改为只吸收格挡后剩余的未被格挡伤害。
	[HarmonyPatch(typeof(WuppysLoyaltyPower), nameof(WuppysLoyaltyPower.ModifyPreBlockDamageTarget))]
	[HextechPatch("rune.rzdiy144.wuppy-unblocked-only", "升级：瓦皮", Rune = typeof(RzdiyHex144Rune))]
	private static class WuppyUnblockedOnlyPatch
	{
		[HarmonyPrefix]
		private static bool Prefix(WuppysLoyaltyPower __instance, Creature? target, ref Creature? __result)
		{
			if (__instance.Owner.PetOwner?.GetRelic<RzdiyHex144Rune>() == null)
			{
				return true;
			}

			__result = target;
			return false;
		}
	}
}

/// <summary>每当你造成未被格挡的伤害时，下回合你的能量+1，每回合至多触发两次。</summary>
public sealed partial class RzdiyHex145Rune : RzdiyHexBatchRune
{
	private const int MaxTriggersPerTurn = 2;
	private int _triggersThisTurn;

	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
	{
		if (Owner.Creature.IsDead
			|| result.UnblockedDamage <= 0
			|| target.Side != CombatSide.Enemy
			|| !IsDamageFromOwner(dealer, cardSource)
			|| !CombatManager.Instance.IsInProgress
			|| Owner.Creature.CombatState == null)
		{
			return;
		}

		EnsureTurnScopedStateCurrent(() => _triggersThisTurn = 0);
		if (!TryConsumeTurnProc(ref _triggersThisTurn, MaxTriggersPerTurn))
		{
			return;
		}

		Flash();
		await PowerCmd.Apply<EnergyNextTurnPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, null);
	}
}

/// <summary>178. 冥想：在你的回合结束时，若你本回合打出的牌不超过1张，获得再生（已损生命每满10%最大生命+1层，至少1层至多10层）。拥有再生时受伤-50%，下回合第一张攻击牌费用为0；打出攻击牌、回合内额外抽牌或受到敌方负面效果后移除再生。</summary>
public sealed partial class RzdiyHex147Rune : RzdiyHexBatchRune
{
	private const decimal RegenDamageMultiplier = 0.5m;
	private const int MaxRegenStacks = 10;
	private bool _freeAttackPending;

	protected override bool IsRoleAllowed(Player player) => true;

	public override Task BeforeCombatStart()
	{
		_freeAttackPending = false;
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_freeAttackPending = false;
		return Task.CompletedTask;
	}

	public override async Task AfterTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side != Owner.Creature.Side || Owner.Creature.IsDead)
		{
			return;
		}

		HextechCombatState? combatState = Owner.Creature.CombatState;
		if (combatState == null || CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}

		// 上一回合挂起的“第一张攻击牌免费”在本回合结束仍未用掉则作废，再按本回合出牌数重新判定。
		_freeAttackPending = false;
		int cardsPlayed = CombatManager.Instance.History.CardPlaysStarted
			.Count(entry => entry.HappenedThisTurn(combatState) && entry.CardPlay.Player == Owner);
		if (cardsPlayed > 1)
		{
			return;
		}

		int missingHp = Math.Max(0, Owner.Creature.MaxHp - Owner.Creature.CurrentHp);
		// 按已损失生命给层数：每损失 10% 最大生命 +1 层，至少 1 层、最多 10 层（当前生命越低越多）。
		int regen = Math.Clamp(
			missingHp > 0 ? missingHp * 10 / Math.Max(1, Owner.Creature.MaxHp) : 0,
			1,
			MaxRegenStacks);
		Flash();
		await PowerCmd.Apply<RegenPower>(choiceContext, Owner.Creature, regen, Owner.Creature, null);
		_freeAttackPending = true;
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Card.Owner != Owner || Owner.Creature.IsDead)
		{
			return;
		}

		if (cardPlay.Card.Type != CardType.Attack)
		{
			return;
		}

		_freeAttackPending = false;
		await RemoveRegenIfPresent();
	}

	public override async Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
	{
		// 起手抽牌(fromHandDraw)是回合开始的固定摸牌，不属于“回合内抽牌”；只有回合内额外抽牌才移除再生。
		if (card.Owner != Owner
			|| fromHandDraw
			|| Owner.Creature.IsDead
			|| !CombatManager.Instance.IsPartOfPlayerTurn(Owner))
		{
			return;
		}

		await RemoveRegenIfPresent();
	}

	public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
	{
		if (Owner.Creature.IsDead
			|| amount <= 0m
			|| power.Owner != Owner.Creature
			|| applier is not { Side: CombatSide.Enemy }
			|| power.GetTypeForAmount(amount) != PowerType.Debuff)
		{
			return;
		}

		await RemoveRegenIfPresent();
	}

	public override bool TryModifyEnergyCostInCombatLate(CardModel card, decimal originalCost, out decimal modifiedCost)
	{
		modifiedCost = originalCost;
		if (!_freeAttackPending
			|| card.Owner != Owner
			|| card.Type != CardType.Attack
			|| card.Pile?.Type is not (PileType.Hand or PileType.Play))
		{
			return false;
		}

		modifiedCost = 0m;
		return true;
	}

	public override decimal ModifyDamageMultiplicativeCompat(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		if (amount <= 0m || target != Owner.Creature)
		{
			return 1m;
		}

		return Owner.Creature.GetPowerAmount<RegenPower>() > 0 ? RegenDamageMultiplier : 1m;
	}

	private async Task RemoveRegenIfPresent()
	{
		if (Owner.Creature.IsDead || Owner.Creature.GetPowerAmount<RegenPower>() <= 0)
		{
			return;
		}

		await PowerCmd.Remove<RegenPower>(Owner.Creature);
	}
}

/// <summary>获得时拿到一个钢笔尖。你的钢笔尖触发频率改为每2次攻击后，下一次攻击伤害翻倍。</summary>
public sealed partial class RzdiyHex148Rune : RzdiyHexBatchRune
{
	private static readonly MethodInfo PenNibAttacksPlayedSetter =
		typeof(PenNib).GetProperty(nameof(PenNib.AttacksPlayed))!.GetSetMethod(nonPublic: true)!;

	public override bool HasUponPickupEffect => true;

	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task AfterObtained()
	{
		if (Owner.GetRelic<PenNib>() != null)
		{
			return;
		}

		Flash();
		PenNib penNib = (PenNib)ModelDb.Relic<PenNib>().ToMutable();
		SaveManager.Instance.MarkRelicAsSeen(penNib);
		await RelicCmd.Obtain(penNib, Owner);
	}

	// 复用原版 PenNib 的整条触发链：第 2 次攻击后把 AttacksPlayed 顶到 9，下一次攻击的 NotifyAttackPlayed
	// 就会自然进位成 0、设置 AttackToDouble 并造成双倍伤害（原版 10 次一循环改成 2 次一循环）。
	[HarmonyPatch(typeof(PenNib), nameof(PenNib.NotifyAttackPlayed))]
	[HextechPatch("rune.rzdiy148.pen-nib-two", "升级：钢笔尖", Rune = typeof(RzdiyHex148Rune))]
	private static class PenNibTwoAttackPatch
	{
		[HarmonyPostfix]
		private static void Postfix(PenNib __instance)
		{
			if (__instance.Owner?.GetRelic<RzdiyHex148Rune>() == null)
			{
				return;
			}

			int attacksPlayed = __instance.AttacksPlayed;
			if (attacksPlayed >= 2 && attacksPlayed < 9)
			{
				PenNibAttacksPlayedSetter.Invoke(__instance, new object[] { 9 });
			}
		}
	}
}

/// <summary>所有消耗[箭矢]的牌不再需要箭矢，手中有几张箭矢的话会额外造成几次等额伤害。</summary>
public sealed partial class RzdiyHex149Rune : RzdiyHexBatchRune
{
	private CardModel? _bonusArrowCard;
	private int _bonusArrowCount;
	private bool _hitCountBonusApplied;

	protected override bool IsRoleAllowed(Player player) => IsFoolPlayer(player);

	public override Task BeforeCardPlayed(CardPlay cardPlay)
	{
		if (cardPlay.Card.Owner == Owner && cardPlay.Card.Tags.Contains(CardTag.Shoot))
		{
			_bonusArrowCard = cardPlay.Card;
			_bonusArrowCount = ArrowCmd.GetAvailableArrowCount(Owner);
			_hitCountBonusApplied = false;
		}

		return Task.CompletedTask;
	}

	public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (ReferenceEquals(cardPlay.Card, _bonusArrowCard))
		{
			_bonusArrowCard = null;
			_bonusArrowCount = 0;
			_hitCountBonusApplied = false;
		}

		return Task.CompletedTask;
	}

	// “额外造成几次等额伤害”：常规 Shoot 牌走原版 AttackCommand 的命中次数 Hook，追加等同于可用箭矢数的等额命中。
	public override int ModifyAttackHitCount(AttackCommand attack, int hitCount)
	{
		if (_bonusArrowCount <= 0
			|| !attack.DamageProps.HasFlag(ValueProp.FromArrow)
			|| attack.ModelSource is not CardModel card
			|| card.Owner != Owner
			|| !ReferenceEquals(card, _bonusArrowCard))
		{
			return hitCount;
		}

		_hitCountBonusApplied = true;
		return hitCount + _bonusArrowCount;
	}

	public override decimal ModifyDamageAdditiveCompat(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		if (amount <= 0m
			|| _bonusArrowCount <= 0
			|| _hitCountBonusApplied
			|| cardSource == null
			|| !ReferenceEquals(cardSource, _bonusArrowCard)
			|| !props.HasFlag(ValueProp.FromArrow))
		{
			return 0m;
		}

		// 直伤路径（如 RainShot 不走 AttackCommand）：同样按可用箭矢数追加等额伤害；
		// 常规 Shoot 牌已由 ModifyAttackHitCount 增加命中次数，这里不再重复。
		// 每命中一次都按等额数值追加（乘区由伤害管线统一结算）。
		return amount * _bonusArrowCount;
	}

	// 没有可用箭矢时，借出原版同形的 ArrowSlot 走完整条射击/扎穿流程，但该槽不进入玩家箭矢列表：
	// 既不消耗箭矢，也不会让玩家平白多出永久箭矢槽（不再需要箭矢）。
	[HarmonyPatch(typeof(ArrowCmd), nameof(ArrowCmd.TryShootArrow), typeof(Player), typeof(PlayerChoiceContext), typeof(CardModel))]
	[HextechPatch("rune.rzdiy149.arrow-supply", "无限", Rune = typeof(RzdiyHex149Rune))]
	private static class ArrowSupplyPatch
	{
		[HarmonyPrefix]
		private static bool Prefix(Player player, PlayerChoiceContext context, CardModel? source, ref Task<ArrowSlot?> __result)
		{
			if (player.GetRelic<RzdiyHex149Rune>() == null || ArrowCmd.GetAvailableArrowCount(player) > 0)
			{
				return true;
			}

			__result = ShootWithVirtualArrowAsync(player, context, source);
			return false;
		}

		private static async Task<ArrowSlot?> ShootWithVirtualArrowAsync(Player player, PlayerChoiceContext context, CardModel? source)
		{
			HextechCombatState? combatState = player.Creature.CombatState;
			if (combatState == null)
			{
				return null;
			}

			ArrowSlot arrow = new(player) { Status = ArrowStatus.Away };
			CombatManager.Instance.History.ArrowShot(combatState, arrow);
			await MegaCrit.Sts2.Core.Hooks.Hook.AfterArrowShot(combatState, player, arrow, context, source);
			return arrow;
		}
	}
}