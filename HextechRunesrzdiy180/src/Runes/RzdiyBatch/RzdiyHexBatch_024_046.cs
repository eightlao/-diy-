using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Models.Potions;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Potions;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Saves;

namespace HextechRunes;

internal static class RzdiyHexBatch024046Helper
{
	internal static CardModel CreateMaxUpgradedCard<T>(Player owner) where T : CardModel
	{
		CardModel card = owner.RunState.CreateCard<T>(owner);
		UpgradeToMax(card);
		return card;
	}

	// 2026-12-21：战斗中生成牌必须经 CombatState.CreateCard 登记进 CombatState._allCards。
	// RunState.CreateCard 只进 RunState，新牌没有 CombatState 归属；等它加入手牌后 CardModel.CombatState 会
	// 因 Pile 是战斗堆而回退读 Owner.Creature.CombatState，但 CombatState.ContainsCard 仍为 false
	// → 打出时 CardPileCmd.AddDuringManualCardPlay 抛 "must be added to a CombatState before playing it" → 卡留在空中。
	// 幸运方块 040 的 AfterCardGeneratedForCombat 在战斗中生成 地狱之刃/声东击西/白噪声 时走这里。
	internal static CardModel CreateMaxUpgradedCardForCombat<T>(Player owner) where T : CardModel
	{
		CardModel card = owner.Creature.CombatState is { } combatState
			? combatState.CreateCard<T>(owner)
			: owner.RunState.CreateCard<T>(owner);
		UpgradeToMax(card);
		return card;
	}

	internal static void UpgradeToMax(CardModel card)
	{
		for (int i = 0; i < 16 && card.IsUpgradable && card.CurrentUpgradeLevel < card.MaxUpgradeLevel; i++)
		{
			CardCmd.Upgrade(card, CardPreviewStyle.None);
		}
	}
}

/// <summary>你每打出一张能力牌，获得两点力量</summary>
public sealed partial class RzdiyHex024Rune : RzdiyHexBatchRune
{
	private const decimal StrengthPerPowerCard = 2m;


	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Player != Owner
			|| cardPlay.Card.Type != CardType.Power
			|| Owner.Creature.IsDead
			|| Owner.Creature.CombatState == null
			|| CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}

		Flash();
		await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, StrengthPerPowerCard, Owner.Creature, cardPlay.Card);
	}
}

/// <summary>本层每场战斗胜利后，固定掉落一个先古遗物，你无法跳过你的遗物选项</summary>
public sealed partial class RzdiyHex025Rune : RzdiyHexBatchRune, IHextechSharedCombatVictoryRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	// round139：文案「本层」= 当前幕。记录获得时所在 Act；进入下一幕即失效（给遗物/锁跳过一起失效）。
	// 旧存档没有此字段（-1）时用 FloorAddedToDeck 推断是否本幕获得，见 IsActiveInCurrentAct。
	// round156 多人修复：SaveIfNotTypeDefault 会把 ActIndex=0 当作 int 类型默认值而省略（0==default），
	// 非持有者反序列化后回到属性初始化值 -1，而持有者内存里是 0 → 回合开始 checksum 不同步。
	// 改用 SaveIfNotPropertyDefault：拿候选值与新建实例的属性默认值 -1 比较，0 会正常写入序列化。
	[SavedProperty(SerializationCondition.SaveIfNotPropertyDefault)]
	public int SavedActiveActIndex { get; set; } = -1;

	public override Task AfterObtained()
	{
		SavedActiveActIndex = Owner.RunState.CurrentActIndex;
		return Task.CompletedTask;
	}

	private bool IsActiveInCurrentAct()
	{
		var runState = Owner.RunState;
		if (SavedActiveActIndex >= 0)
		{
			return SavedActiveActIndex == runState.CurrentActIndex;
		}

		// round139 旧存档没有 SavedActiveActIndex（-1）：用 RelicCmd.Obtain 写入的 FloorAddedToDeck 与当前幕起始
		// TotalFloor（MapPointHistory 前几幕条目之和）对照，推断是否本幕获得。
		// round156：这里只判定、不回写字段。不同客户端调用 IsActiveInCurrentAct 的时机可能不同，
		// 在一边回写 SavedActiveActIndex 会让旧档迁移本身变成新的 state divergence 来源。
		int priorFloor = 0;
		var history = runState.MapPointHistory;
		for (int a = 0; a < runState.CurrentActIndex && a < history.Count; a++) priorFloor += history[a].Count;
		return FloorAddedToDeck >= priorFloor;
	}

	// 与 HextechSharedCombatVictoryRuneBase 相同口径：联机由 Mayhem 按玩家顺序统一调用，单机由自身 AfterCombatVictory 调用。
	public override Task AfterCombatVictory(CombatRoom room)
	{
		return IsNetworkMultiplayer() ? Task.CompletedTask : ApplySharedCombatVictory(room);
	}

	public Task ApplySharedCombatVictory(CombatRoom room)
	{
		if (Owner.Creature.IsDead)
		{
			return Task.CompletedTask;
		}

		if (!IsActiveInCurrentAct())
		{
			return Task.CompletedTask;
		}

		RelicModel? relic = PickAncientRelic(Owner);
		if (relic == null)
		{
			return Task.CompletedTask;
		}

		Flash();
		room.AddExtraReward(Owner, new RelicReward(relic.ToMutable(), Owner));
		return Task.CompletedTask;
	}

	// 先古遗物不在普通遗物池里，只能从各先古之民的“全部可能选项”里收集；按稳定哈希挑选，联机两端一致。
	private static RelicModel? PickAncientRelic(Player player)
	{
		IRunState runState = player.RunState;
		try
		{
			// 注意：EventOption.Relic 是 mutable clone（WithRelic 存的是 ToMutable）。
			// 直接把它作为候选再 relic.ToMutable() 会抛 MutableModelException，AfterCombatVictory 中断→战后卡死。
			// 这里先统一转回 canonical（ModelDb.GetById），Pick 后再在 ApplySharedCombatVictory 里 ToMutable 发放。
			List<RelicModel> pool = ModelDb.AllAncients
				.SelectMany(static ancient => ancient.AllPossibleOptions)
				.Select(static option => option.Relic)
				.OfType<RelicModel>()
				.Select(static relic => ModelDb.GetById<RelicModel>(relic.Id))
				.Where(static relic => relic.Rarity == RelicRarity.Ancient)
				.Where(relic => relic.IsAllowed(runState))
				.DistinctBy(static relic => relic.Id)
				.OrderBy(static relic => relic.Id.Entry, StringComparer.Ordinal)
				.ToList();
			if (pool.Count == 0)
			{
				pool = ModelDb.AllRelics
					.Where(static relic => relic.Rarity == RelicRarity.Ancient)
					.Where(relic => relic.IsAllowed(runState))
					.DistinctBy(static relic => relic.Id)
					.OrderBy(static relic => relic.Id.Entry, StringComparer.Ordinal)
					.ToList();
			}
			if (pool.Count == 0)
			{
				return null;
			}

			// round136：用户要求「同个遗物可以反复获取」——不再优先/限制为未持有，始终从完整先古遗物池抽；
			// 已持有的遗物仍在池内，可以连续多场战斗重复拿到（RelicCmd.Obtain/RelicReward 都允许重复持有）。
			List<RelicModel> candidates = pool;
			return HextechStableRandom.Pick(
				candidates,
				(RunState)runState,
				static relic => relic.Id.Entry,
				"rzdiy025-ancient-relic",
				HextechStableRandom.PlayerKey(player),
				runState.CurrentActIndex.ToString(),
				runState.TotalFloor.ToString());
		}
		catch (Exception)
		{
			return null;
		}
	}

	// “你无法跳过你的遗物选项”：原版没有单项锁跳 Hook，只有在 NRewardsScreen.TryEnableProceedButton 里才能决定
	// 跳过/继续按钮是否放行。这里在其 Postfix 后复核：仍存在未领取的 RelicReward 时禁用按钮；
	// 领走遗物后下一次 TryEnableProceedButton 会照常把按钮（乃至剩余奖励的“跳过”）放行。
	[HarmonyPatch(typeof(NRewardsScreen), "TryEnableProceedButton")]
	private static class RelicRewardCannotBeSkippedPatch
	{
		[HarmonyPostfix]
		private static void Postfix(NRewardsScreen __instance)
		{
			try
			{
				Traverse traverse = Traverse.Create(__instance);
				RewardsSet? rewardsSet = traverse.Field("_rewardsSet").GetValue<RewardsSet>();
				if (rewardsSet == null)
				{
					return;
				}

				bool hasActiveRune = false;
				foreach (RzdiyHex025Rune rune in rewardsSet.Player.Relics.OfType<RzdiyHex025Rune>())
				{
					if (rune.IsActiveInCurrentAct())
					{
						hasActiveRune = true;
						break;
					}
				}
				if (!hasActiveRune)
				{
					return;
				}

				bool hasUnclaimedRelicReward = rewardsSet.Rewards.Any(static reward => reward is RelicReward && !reward.SuccessfullySelected);
				if (!hasUnclaimedRelicReward)
				{
					return;
				}

				NProceedButton? proceedButton = traverse.Field("_proceedButton").GetValue<NProceedButton>();
				proceedButton?.Disable();
			}
			catch (Exception)
			{
			}
		}
	}
}

/// <summary>你的药剂持有上限+2，进入战斗时额外获得两瓶异蛇之油，你的异蛇之油无法丢弃</summary>
public sealed partial class RzdiyHex026Rune : RzdiyHexBatchRune
{
	private const int ExtraPotionSlotCount = 2;
	private const int SneckoOilsPerCombat = 2;

	public override bool HasUponPickupEffect => true;


	protected override bool IsRoleAllowed(Player player) => true;

	public override Task AfterObtained()
	{
		Flash();
		Owner.AddToMaxPotionCount(ExtraPotionSlotCount);
		return Task.CompletedTask;
	}

	public override async Task BeforeCombatStart()
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		for (int i = 0; i < SneckoOilsPerCombat; i++)
		{
			PotionProcureResult result = await PotionCmd.TryToProcure<SneckoOil>(Owner);
			if (!result.success)
			{
				break;
			}
		}
	}

	// “你的异蛇之油无法丢弃”：原版丢弃药剂统一走 PotionCmd.Discard（药水栏丢弃按钮/丢弃动作都经它）。
	// 注意：DiscardPotionGameAction 的 OnDiscardButtonPressed 会先 _holder.DisableUntilPotionRemoved()（关弹窗并把槽置灰），
	// 然后等 PotionDiscarded 事件来清槽。若只让 PotionCmd.Discard 空返回，事件永远不来，该药水槽永久灰掉=“卡死”。
	// 因此 UI 层（NPotionPopup.OnDiscardButtonPressed）直接拦截：关弹窗、不入队，槽保持可用。
	[HarmonyPatch(typeof(NPotionPopup), "OnDiscardButtonPressed")]
	private static class SneckoOilDiscardButtonPatch
	{
		private static readonly FieldInfo PopupHolderField = typeof(NPotionPopup).GetField("_holder", BindingFlags.Instance | BindingFlags.NonPublic);

		[HarmonyPrefix]
		private static bool Prefix(NPotionPopup __instance)
		{
			try
			{
				if (PopupHolderField?.GetValue(__instance) is NPotionHolder { Potion: { Model: SneckoOil potion } }
					&& potion.Owner.GetRelic<RzdiyHex026Rune>() != null)
				{
					__instance.Remove();
					return false;
				}
			}
			catch (Exception ex)
			{
				HextechLog.Warn("Rzdiy026", $"SneckoOil discard popup block failed: {ex.GetType().Name}: {ex.Message}");
			}

			return true;
		}
	}

	// 其它调用方仍可能直接走 PotionCmd.Discard（脚本/事件）：拦截并复刻 DiscardPotionGameAction.CancelAction 的 UI 取消清理，
	// 避免出现“药水还在但槽位被置灰”的半取消状态。
	[HarmonyPatch(typeof(PotionCmd), nameof(PotionCmd.Discard))]
	private static class SneckoOilCannotBeDiscardedPatch
	{
		[HarmonyPrefix]
		private static bool Prefix(PotionModel potion, ref Task __result)
		{
			try
			{
				if (potion is SneckoOil && potion.Owner.GetRelic<RzdiyHex026Rune>() != null)
				{
					try
					{
						if (MegaCrit.Sts2.Core.Context.LocalContext.IsMe(potion.Owner)
							&& MegaCrit.Sts2.Core.Nodes.NRun.Instance?.GlobalUi?.TopBar?.PotionContainer is { } container)
						{
							container.OnPotionUseOrDiscardCanceled(potion);
						}
						potion.AfterUsageCanceled();
					}
					catch (Exception ex)
					{
						HextechLog.Warn("Rzdiy026", $"SneckoOil discard cancel cleanup failed: {ex.GetType().Name}: {ex.Message}");
					}

					__result = Task.CompletedTask;
					return false;
				}
			}
			catch (Exception)
			{
			}

			return true;
		}
	}
}

/// <summary>获得异蛇之眼，为你卡组里所有未附魔的卡附魔蛇行</summary>
public sealed partial class RzdiyHex027Rune : RzdiyHexBatchRune
{
	public override bool HasUponPickupEffect => true;


	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task AfterObtained()
	{
		if (Owner.GetRelic<SneckoEye>() == null)
		{
			await RelicCmd.Obtain(ModelDb.Relic<SneckoEye>().ToMutable(), Owner);
		}

		EnchantmentModel canonicalEnchantment = ModelDb.Enchantment<Slither>();
		List<CardModel> cards = Owner.Deck.Cards
			.Where(card => card.Enchantment == null && canonicalEnchantment.CanEnchant(card))
			.ToList();
		if (cards.Count == 0)
		{
			return;
		}

		Flash();
		foreach (CardModel card in cards)
		{
			CardCmd.Enchant(canonicalEnchantment.ToMutable(), card, 1m);
		}
	}
}

/// <summary>获得一张机械降神</summary>
public sealed partial class RzdiyHex028Rune : RzdiyHexBatchRune
{
	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<DeusExMachinaCard>(),
		HoverTipFactory.FromCard<MiracleCard>()
	];

	protected override bool IsRoleAllowed(Player player) => true;

	// 机械降神（Deus Ex Machina，StS1 观者稀有技能）与本文件配套的 Extra_group2.cs 中实装：
	// 无法打出；抽到时将 2（升级 3）张“奇迹”加入手牌，并消耗自身。
	public override async Task AfterObtained()
	{
		Flash();
		CardModel card = Owner.RunState.CreateCard<DeusExMachinaCard>(Owner);
		CardPileAddResult result = await CardPileCmd.Add(card, PileType.Deck);
		SaveManager.Instance.MarkCardAsSeen(card);
		CardCmd.PreviewCardPileAdd(result, 2f);
	}
}

/// <summary>你的新生之喜可以额外随机生成先古卡，拾起时将一张新生之喜加入牌组</summary>
public sealed partial class RzdiyHex029Rune : RzdiyHexBatchRune
{
	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<BundleOfJoy>()
	];

	protected override bool IsRoleAllowed(Player player) => IsRegentPlayer(player);

	public override async Task AfterObtained()
	{
		Flash();
		CardModel card = Owner.RunState.CreateCard<BundleOfJoy>(Owner);
		CardPileAddResult result = await CardPileCmd.Add(card, PileType.Deck);
		SaveManager.Instance.MarkCardAsSeen(card);
		CardCmd.PreviewCardPileAdd(result, 2f);
	}

	// 把先古牌池并入原版的无色牌池：照原版生成 count 张牌，但候选池里含先古卡，因此有概率抽出先古牌。
	// 原版 CardFactory.FilterForCombat 会剔除 Ancient，所以按同一套“战斗可生成+本局可用”的条件自己合并过滤；稳定随机保证多端同结果。
	[HarmonyPatch(typeof(BundleOfJoy), "OnPlay")]
	private static class BundleOfJoyAncientGenerationPatch
	{
		[HarmonyPrefix]
		private static bool Prefix(BundleOfJoy __instance, ref Task __result)
		{
			Player? owner = __instance.Owner;
			if (owner == null || owner.GetRelic<RzdiyHex029Rune>() == null)
			{
				return true;
			}

			__result = GenerateFromCombinedPoolAsync(__instance, owner);
			return false;
		}

		private static async Task GenerateFromCombinedPoolAsync(BundleOfJoy bundle, Player owner)
		{
			if (owner.Creature.IsDead || owner.Creature.CombatState is not HextechCombatState combatState)
			{
				return;
			}

			List<CardModel> pool = BuildCombinedGenerationPool(owner);
			if (pool.Count == 0)
			{
				return;
			}

			int count = bundle.DynamicVars.Cards.IntValue;
			List<CardModel> generated = HextechStableRandom.PickDistinct(
				pool,
				count,
				(RunState)owner.RunState,
				HextechStableRandom.CardKey,
				"rdiy-029-bundle",
				HextechStableRandom.PlayerKey(owner),
				bundle.CurrentPlayIndex.ToString(),
				combatState.RoundNumber.ToString())
				.Select(canonical => combatState.CreateCard(canonical, owner))
				.ToList();
			if (generated.Count == 0)
			{
				return;
			}

			await HextechCardGeneration.AddGeneratedCardsToCombat(generated, PileType.Hand, addedByPlayer: true);
		}

		private static List<CardModel> BuildCombinedGenerationPool(Player owner)
		{
			// 原本的无色池：与 CardFactory.GetDistinctForCombat 相同的 FilterForRun + FilterForCombat 条件。
			List<CardModel> pool = CardFactory.FilterForCombat(
					ModelDb.CardPool<ColorlessCardPool>().GetUnlockedCards(owner.UnlockState, owner.RunState.CardMultiplayerConstraint))
				.Where(card => card.IsAllowedInRun(owner.RunState))
				.ToList();

			// 先古牌池：沿用“角色池里可解锁的 Ancient”口径（空时回退全部角色），并应用同套战斗可生成/本局可用过滤。
			List<CardModel> ancientPool = owner.Character.CardPool
				.GetUnlockedCards(owner.UnlockState, owner.RunState.CardMultiplayerConstraint)
				.Where(static card => card.Rarity == CardRarity.Ancient && !ArchaicTooth.TranscendenceCards.Contains(card))
				.ToList();
			if (ancientPool.Count == 0)
			{
				ancientPool = ModelDb.AllCharacters
					.SelectMany(character => character.CardPool.GetUnlockedCards(owner.UnlockState, owner.RunState.CardMultiplayerConstraint))
					.Where(static card => card.Rarity == CardRarity.Ancient && !ArchaicTooth.TranscendenceCards.Contains(card))
					.DistinctBy(static card => card.Id)
					.ToList();
			}

			pool.AddRange(ancientPool.Where(card => card.CanBeGeneratedInCombat && card.IsAllowedInRun(owner.RunState)));
			return pool.DistinctBy(static card => card.Id).ToList();
		}
	}
}

/// <summary>每当你失去金币时，获得一点最大生命上限</summary>
public sealed partial class RzdiyHex030Rune : RzdiyHexBatchRune
{
	private const decimal MaxHpPerGoldLoss = 1m;

	protected override bool IsRoleAllowed(Player player) => true;

	internal async Task GrantMaxHpForGoldLossAsync()
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		Flash();
		await CreatureCmd.GainMaxHp(Owner.Creature, MaxHpPerGoldLoss);
	}

	// 原版没有“失去金币后”的模型 Hook：PlayerCmd.LoseGold 是商店/事件/偷钱等扣金币的统一入口。
	// 用余额差额确认确实扣掉了金币（扣款被 0 下限截断、并没有真的失去时不触发）；每次失去事件获得 1 点最大生命。
	[HarmonyPatch(typeof(PlayerCmd), nameof(PlayerCmd.LoseGold))]
	private static class LoseGoldGrantsMaxHpPatch
	{
		[HarmonyPrefix]
		private static void Prefix(Player player, out int __state)
		{
			__state = player.Gold;
		}

		[HarmonyPostfix]
		private static void Postfix(Player player, int __state, ref Task __result)
		{
			if (player.Gold >= __state)
			{
				return;
			}

			RzdiyHex030Rune? rune = player.GetRelic<RzdiyHex030Rune>();
			if (rune == null || player.Creature.IsDead)
			{
				return;
			}

			__result = GrantAfterAsync(__result, rune);
		}

		private static async Task GrantAfterAsync(Task original, RzdiyHex030Rune rune)
		{
			await original;
			await rune.GrantMaxHpForGoldLossAsync();
		}
	}
}

/// <summary>每生成或抽到两张状态牌，生成一点能量</summary>
public sealed partial class RzdiyHex031Rune : RzdiyHexBatchRune
{
	private const int StatusCardsPerEnergy = 2;
	private const decimal EnergyPayoff = 1m;

	private int _statusCardsCounted;

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedStatusCardsCounted
	{
		get => _statusCardsCounted;
		set => _statusCardsCounted = Math.Max(0, value);
	}

	protected override bool IsRoleAllowed(Player player) => IsDefectPlayer(player);

	public override Task BeforeCombatStart()
	{
		_statusCardsCounted = 0;
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_statusCardsCounted = 0;
		return Task.CompletedTask;
	}

	public override async Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
	{
		if (card.Owner != Owner || card.Type != CardType.Status || Owner.Creature.IsDead)
		{
			return;
		}

		await CountStatusCardAsync();
	}

	public override async Task AfterCardGeneratedForCombat(CardModel card, Player? creator)
	{
		if (creator != Owner || card.Owner != Owner || card.Type != CardType.Status || Owner.Creature.IsDead)
		{
			return;
		}

		await CountStatusCardAsync();
	}

	private async Task CountStatusCardAsync()
	{
		_statusCardsCounted++;
		if (_statusCardsCounted < StatusCardsPerEnergy)
		{
			return;
		}

		_statusCardsCounted -= StatusCardsPerEnergy;
		Flash();
		await PlayerCmd.GainEnergy(EnergyPayoff, Owner);
	}
}

/// <summary>你的打击和防御升级后从卡组中移除</summary>
public sealed partial class RzdiyHex032Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => player.RunState.CurrentActIndex == 0;

	// 原版没有“升级后”模型 Hook：CardCmd.Upgrade 是休息处锻造/事件/卡牌等升级路径的统一入口。
	// 挂在批量重载上（单张重载会转调它），对“刚升级且仍在牌组里”的打击/防御执行移除。
	[HarmonyPatch(typeof(CardCmd), nameof(CardCmd.Upgrade), typeof(IEnumerable<CardModel>), typeof(CardPreviewStyle))]
	private static class UpgradedStrikeOrDefendRemovalPatch
	{
		[HarmonyPrefix]
		private static void Prefix(IEnumerable<CardModel> cards, out List<CardModel>? __state)
		{
			__state = null;
			try
			{
				__state = cards.ToList();
			}
			catch (Exception)
			{
			}
		}

		[HarmonyPostfix]
		private static void Postfix(List<CardModel>? __state)
		{
			if (__state == null || __state.Count == 0)
			{
				return;
			}

			List<CardModel> toRemove = new();
			foreach (CardModel card in __state)
			{
				try
				{
					if (card.Pile?.Type != PileType.Deck)
					{
						continue;
					}
					Player? owner = card.Owner;
					if (owner == null || owner.GetRelic<RzdiyHex032Rune>() == null)
					{
						continue;
					}
					if (!card.Tags.Contains(CardTag.Strike) && !card.Tags.Contains(CardTag.Defend))
					{
						continue;
					}
					toRemove.Add(card);
				}
				catch (Exception)
				{
				}
			}

			if (toRemove.Count > 0)
			{
				TaskHelper.RunSafely(RemoveFromDeckAsync(toRemove));
			}
		}

		private static async Task RemoveFromDeckAsync(List<CardModel> cards)
		{
			try
			{
				List<CardModel> remaining = cards.Where(card => card.Pile?.Type == PileType.Deck).ToList();
				if (remaining.Count > 0)
				{
					await CardPileCmd.RemoveFromDeck(remaining, showPreview: true);
				}
			}
			catch (Exception)
			{
			}
		}
	}
}

/// <summary>将你的所有攻击牌全部变化为交锋</summary>
public sealed partial class RzdiyHex033Rune : RzdiyHexBatchRune
{
	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Clash>()
	];

	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task AfterObtained()
	{
		List<CardModel> cards = Owner.Deck.Cards
			.Where(static card => card.Type == CardType.Attack && card.IsTransformable)
			.ToList();
		if (cards.Count == 0)
		{
			return;
		}

		List<CardTransformation> transformations = cards
			.Select(card => CardTransformUpgradeHelper.CreateFixedReplacementTransformation(
				card,
				Owner.RunState.CreateCard<Clash>(Owner)))
			.ToList();
		Flash();
		await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout);
	}
}

/// <summary>打出技能牌时，你手上每额外有一张技能牌，这张牌多获得3点格挡</summary>
public sealed partial class RzdiyHex034Rune : RzdiyHexBatchRune
{
	private const decimal BlockPerOtherSkill = 3m;
	private int _otherSkillsAtPlay;
	private bool _blockModifiedThisPlay;

	protected override bool IsRoleAllowed(Player player) => true;

	// 在打出前快照“手上除这张牌外的技能牌数量”。
	public override Task BeforeCardPlayed(CardPlay cardPlay)
	{
		if (cardPlay.Player == Owner && HextechCardEffectTypes.IsSkillForEffects(cardPlay.Card))
		{
			_otherSkillsAtPlay = PileType.Hand.GetPile(Owner).Cards.Count(
				card => !ReferenceEquals(card, cardPlay.Card) && HextechCardEffectTypes.IsSkillForEffects(card));
			_blockModifiedThisPlay = false;
		}

		return Task.CompletedTask;
	}

	// “这张牌多获得3点格挡”：走原版格挡数值管线，为本次技能牌获得的格挡加上 3 × 其它手牌技能数。
	public override decimal ModifyBlockAdditive(Creature target, decimal block, ValueProp props, CardModel? cardSource, CardPlay? cardPlay)
	{
		if (cardPlay == null
			|| cardSource == null
			|| cardSource.Owner != Owner
			|| !ReferenceEquals(cardPlay.Card, cardSource)
			|| target != Owner.Creature
			|| !HextechCardEffectTypes.IsSkillForEffects(cardSource)
			|| _otherSkillsAtPlay <= 0
			|| _blockModifiedThisPlay)
		{
			return 0m;
		}

		_blockModifiedThisPlay = true;
		return BlockPerOtherSkill * _otherSkillsAtPlay;
	}

	// 兜底：有些技能牌本身不走格挡数值管线（不产生格挡）；此时这张牌按“3 × 其它手牌技能数”获得格挡。
	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Player != Owner || !HextechCardEffectTypes.IsSkillForEffects(cardPlay.Card))
		{
			return;
		}

		int otherSkills = _otherSkillsAtPlay;
		bool blockAlreadyModified = _blockModifiedThisPlay;
		_otherSkillsAtPlay = 0;
		_blockModifiedThisPlay = false;
		if (otherSkills <= 0
			|| blockAlreadyModified
			|| Owner.Creature.IsDead
			|| Owner.Creature.CombatState == null
			|| CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}

		Flash();
		await CreatureCmd.GainBlock(Owner.Creature, BlockPerOtherSkill * otherSkills, ValueProp.Unpowered, cardPlay);
	}
}

/// <summary>随机将你的十张牌变化为带有固有的认知偏差</summary>
public sealed partial class RzdiyHex035Rune : RzdiyHexBatchRune
{
	private const int TransformCount = 10;

	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<BiasedCognition>()
	];

	protected override bool IsRoleAllowed(Player player) => IsDefectPlayer(player);

	public override async Task AfterObtained()
	{
		List<CardModel> candidates = Owner.Deck.Cards
			.Where(static card => card.IsTransformable && card is not BiasedCognition)
			.ToList();
		if (candidates.Count == 0)
		{
			return;
		}

		RunState runState = (RunState)Owner.RunState;
		List<CardModel> selected = HextechStableRandom.PickDistinct(
			candidates,
			Math.Min(TransformCount, candidates.Count),
			runState,
			HextechStableRandom.CardKey,
			"rzdiy035-biased-cognition",
			HextechStableRandom.PlayerKey(Owner),
			runState.CurrentActIndex.ToString(),
			runState.TotalFloor.ToString());
		List<CardTransformation> transformations = selected
			.Select(card => CardTransformUpgradeHelper.CreateFixedReplacementTransformation(
				card,
				Owner.RunState.CreateCard<BiasedCognition>(Owner)))
			.ToList();
		Flash();
		IEnumerable<CardPileAddResult> results = await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout);
		foreach (CardPileAddResult result in results)
		{
			CardModel transformed = result.cardAdded;
			// round141：Transform 失败分支的 cardAdded 可能为 null（036 同样判空），不能把 null 传给 Track/ApplyKeyword。
			if (transformed == null) continue;
			HextechRunesApi.TrackPersistentInnate(transformed);
			CardCmd.ApplyKeyword(transformed, CardKeyword.Innate);
		}
	}

	public override Task AfterCardEnteredCombat(CardModel card)
	{
		if (card.Owner == Owner
			&& card.DeckVersion != null
			&& HextechRunesApi.IsPersistentInnateTracked(card.DeckVersion)
			&& !card.Keywords.Contains(CardKeyword.Innate))
		{
			HextechRunesApi.RestorePersistentInnate(card);
		}

		return Task.CompletedTask;
	}
}

/// <summary>将你的所有攻击牌变化为地狱之刃+</summary>
public sealed partial class RzdiyHex037Rune : RzdiyHexBatchRune
{
	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<InfernalBlade>(upgrade: true)
	];

	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task AfterObtained()
	{
		List<CardModel> cards = Owner.Deck.Cards
			.Where(static card => card.Type == CardType.Attack && card.IsTransformable)
			.ToList();
		if (cards.Count == 0)
		{
			await RzdiyHex040AssemblyHelper.TryAssemble(Owner);
			return;
		}

		List<CardTransformation> transformations = cards
			.Select(card => new CardTransformation(
				card,
				RzdiyHexBatch024046Helper.CreateMaxUpgradedCard<InfernalBlade>(Owner)))
			.ToList();
		Flash();
		await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout);
		await RzdiyHex040AssemblyHelper.TryAssemble(Owner);
	}
}

/// <summary>将你的所有技能牌变化为声东击西+</summary>
public sealed partial class RzdiyHex038Rune : RzdiyHexBatchRune
{
	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Distraction>(upgrade: true)
	];

	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task AfterObtained()
	{
		List<CardModel> cards = Owner.Deck.Cards
			.Where(static card => card.Type == CardType.Skill && card.IsTransformable)
			.ToList();
		if (cards.Count == 0)
		{
			await RzdiyHex040AssemblyHelper.TryAssemble(Owner);
			return;
		}

		List<CardTransformation> transformations = cards
			.Select(card => new CardTransformation(
				card,
				RzdiyHexBatch024046Helper.CreateMaxUpgradedCard<Distraction>(Owner)))
			.ToList();
		Flash();
		await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout);
		await RzdiyHex040AssemblyHelper.TryAssemble(Owner);
	}
}

/// <summary>将你的所有能力牌变化为白噪声+</summary>
public sealed partial class RzdiyHex039Rune : RzdiyHexBatchRune
{
	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<WhiteNoise>(upgrade: true)
	];

	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task AfterObtained()
	{
		List<CardModel> cards = Owner.Deck.Cards
			.Where(static card => card.Type == CardType.Power && card.IsTransformable)
			.ToList();
		if (cards.Count == 0)
		{
			await RzdiyHex040AssemblyHelper.TryAssemble(Owner);
			return;
		}

		List<CardTransformation> transformations = cards
			.Select(card => new CardTransformation(
				card,
				RzdiyHexBatch024046Helper.CreateMaxUpgradedCard<WhiteNoise>(Owner)))
			.ToList();
		Flash();
		await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout);
		await RzdiyHex040AssemblyHelper.TryAssemble(Owner);
	}
}


/// <summary>幸运方块合成：同时持有古怪的武器匣/破背包/旧机箱时，消耗三者并获得幸运方块（原版面包三明治式）。</summary>
internal static class RzdiyHex040AssemblyHelper
{
	public static async Task TryAssemble(Player player)
	{
		if (player.GetRelic<RzdiyHex040Rune>() != null)
		{
			return;
		}

		RzdiyHex037Rune? weapon = player.GetRelic<RzdiyHex037Rune>();
		RzdiyHex038Rune? bag = player.GetRelic<RzdiyHex038Rune>();
		RzdiyHex039Rune? caseBox = player.GetRelic<RzdiyHex039Rune>();
		if (weapon == null || bag == null || caseBox == null)
		{
			return;
		}

		foreach (RelicModel rune in new RelicModel[] { weapon, bag, caseBox })
		{
			await RelicCmd.Remove(rune);
		}

		RelicModel luckyBlock = ModelDb.GetById<RelicModel>(ModelDb.GetId<RzdiyHex040Rune>()).ToMutable();
		SaveManager.Instance.MarkRelicAsSeen(luckyBlock);
		await RelicCmd.Obtain(luckyBlock, player);
	}
}

/// <summary>每当你生成牌时，将其升级，并随机获得一张地狱之刃+或声东击西+或白噪声+至你的牌库(它有可能出现在你的手牌、抽牌堆、或弃牌堆!)</summary>
public sealed partial class RzdiyHex040Rune : RzdiyHexBatchRune
{
	// AsyncLocal 重入闸：只抑制本次 async 生成链（await 出来的后续生成）内的再次触发；独立并发生成不互相抑制。
	private static readonly HextechScopedDepthGuard BonusGenerationGuard = new();
	private int _generationOrdinal;

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedGenerationOrdinal
	{
		get => _generationOrdinal;
		set => _generationOrdinal = Math.Max(0, value);
	}

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<InfernalBlade>(upgrade: true),
		HoverTipFactory.FromCard<Distraction>(upgrade: true),
		HoverTipFactory.FromCard<WhiteNoise>(upgrade: true)
	];

	protected override bool IsRoleAllowed(Player player) => true;

	public override Task BeforeCombatStart()
	{
		_generationOrdinal = 0;
		return Task.CompletedTask;
	}

	public override async Task AfterCardGeneratedForCombat(CardModel card, Player? creator)
	{
		// AfterCardGeneratedForCombat 也会在「敌方给你塞状态牌」时触发（creator == null）；
		// 官方语义 creator == Owner 才是你生成牌（同版 ArsenalPower/AllIsWellPower 等都以 creator == Owner 为条件）。
		// 不能放行 null，否则敌方塞状态牌时 040 也升级它并把「生成牌」的奖励送给你，甚至和 124 祸不单行互相触发。
		if (BonusGenerationGuard.IsActive
			|| card.Owner != Owner
			|| creator != Owner
			|| Owner.Creature.IsDead
			|| Owner.Creature.CombatState is not HextechCombatState combatState)
		{
			return;
		}

		await BonusGenerationGuard.RunAsync(async () =>
		{
			if (card.IsUpgradable && card.CurrentUpgradeLevel < card.MaxUpgradeLevel)
			{
				RzdiyHexBatch024046Helper.UpgradeToMax(card);
			}

			int ordinal = _generationOrdinal++;
			RunState runState = (RunState)Owner.RunState;
			int cardChoice = HextechStableRandom.Index(
				runState,
				3,
				"rzdiy040-bonus-card",
				HextechStableRandom.PlayerKey(Owner),
				combatState.RoundNumber.ToString(),
				ordinal.ToString(),
				card.Id.Entry);
			CardModel bonus = cardChoice switch
			{
				0 => RzdiyHexBatch024046Helper.CreateMaxUpgradedCardForCombat<InfernalBlade>(Owner),
				1 => RzdiyHexBatch024046Helper.CreateMaxUpgradedCardForCombat<Distraction>(Owner),
				_ => RzdiyHexBatch024046Helper.CreateMaxUpgradedCardForCombat<WhiteNoise>(Owner)
			};
			int pileChoice = HextechStableRandom.Index(
				runState,
				3,
				"rzdiy040-bonus-pile",
				HextechStableRandom.PlayerKey(Owner),
				combatState.RoundNumber.ToString(),
				ordinal.ToString(),
				card.Id.Entry);
			PileType pileType = pileChoice switch
			{
				0 => PileType.Hand,
				1 => PileType.Draw,
				_ => PileType.Discard
			};
			Flash();
			await HextechCardGeneration.AddGeneratedCardToCombat(bonus, pileType, addedByPlayer: true);
		});
	}
}

/// <summary>你给予的虚弱翻倍</summary>
public sealed partial class RzdiyHex041Rune : RzdiyHexBatchRune
{

	protected override bool IsRoleAllowed(Player player) => IsSilentPlayer(player);

	public override decimal ModifyPowerAmountGivenMultiplicative(
		PowerModel power,
		Creature giver,
		decimal amount,
		Creature? target,
		CardModel? cardSource)
	{
		if (power is not WeakPower
			|| giver != Owner.Creature
			|| amount <= 0m
			|| target == null
			|| target.Side == Owner.Creature.Side)
		{
			return 1m;
		}

		return 2m;
	}
}

/// <summary>你的属性锻造器费用为0，你在每个商店最多购买4个属性锻造器。</summary>
public sealed partial class RzdiyHex043Rune : RzdiyHexBatchRune
{
	private const int MaxForgePurchasesPerShop = 4;
	private const int ForgeShopPrice = 0;

	protected override bool IsRoleAllowed(Player player) => true;

	// “属性锻造器”= 主模组的商店随机属性锻造器条目（RandomForgeShopRelic）；{Price} 说明文字与实付价都取自它的 DynamicVars。
	// 只改当前拥有本符文的玩家，按持有者逐个生效（不再使用全局售价修正器，避免联机时连累队友）。
	public override decimal ModifyMerchantPrice(Player player, MerchantEntry entry, decimal cost)
	{
		if (player == Owner && entry is MerchantRelicEntry { Model: RandomForgeShopRelic shopRelic })
		{
			shopRelic.SetDisplayedPrice(ForgeShopPrice);
			return ForgeShopPrice;
		}

		return cost;
	}

	// 每个商店的“随机锻造器”条目购买次数记在 RandomForgeShopRelic.PurchaseCount（主模组每次购买成功后 +1，新商店是新实例）。
	// 超过 4 次时在原版购买入口前拦下（主模组 0.113+ 的随机锻造器购买外层的统一入口就是它）。
	[HarmonyPatch(typeof(MerchantEntry), nameof(MerchantEntry.OnTryPurchaseUnsynchronized))]
	private static class ForgePurchaseLimitPatch
	{
		[HarmonyPrefix]
		private static bool Prefix(MerchantEntry __instance, ref Task<bool> __result)
		{
			if (__instance is not MerchantRelicEntry { Model: RandomForgeShopRelic shopRelic })
			{
				return true;
			}

			Player player = __instance.Player;
			if (player.GetRelic<RzdiyHex043Rune>() == null
				|| shopRelic.PurchaseCount < MaxForgePurchasesPerShop)
			{
				return true;
			}

			__instance.InvokePurchaseFailed(PurchaseStatus.FailureOutOfStock);
			__result = Task.FromResult(false);
			return false;
		}
	}
}

/// <summary>选择任意张牌，为其附魔保留，你所有带有保留的牌会调整为两费</summary>
public sealed partial class RzdiyHex045Rune : RzdiyHexBatchRune
{
	public override bool HasUponPickupEffect => true;


	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task AfterObtained()
	{
		EnchantmentModel canonicalEnchantment = ModelDb.Enchantment<Steady>();
		List<CardModel> eligible = Owner.Deck.Cards.Where(canonicalEnchantment.CanEnchant).ToList();
		if (eligible.Count == 0)
		{
			return;
		}

		IEnumerable<CardModel> selected = await CardSelectCmd.FromDeckForEnchantment(
			Owner,
			canonicalEnchantment,
			1,
			new CardSelectorPrefs(CardSelectorPrefs.EnchantSelectionPrompt, 0, eligible.Count)
			{
				Cancelable = true,
				RequireManualConfirmation = true
			});
		foreach (CardModel card in selected)
		{
			Flash();
			CardCmd.Enchant(canonicalEnchantment.ToMutable(), card, 1m);
			CardCmd.Preview(card);
		}
	}

	// “所有带有保留的牌会调整为两费”：战斗中带保留词条（或稳定附魔）的己方牌费用固定为 2。
	public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
	{
		modifiedCost = originalCost;
		if (card.Owner != Owner
			|| card.EnergyCost.CostsX
			|| !(card.Keywords.Contains(CardKeyword.Retain) || card.Enchantment is Steady))
		{
			return false;
		}

		modifiedCost = 2m;
		return originalCost != modifiedCost;
	}
}

/// <summary>回合结束时弃置你的所有手牌，你所有耗能为二的牌耗能减一</summary>
public sealed partial class RzdiyHex046Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task BeforeTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side != Owner.Creature.Side || Owner.Creature.IsDead || Owner.Creature.CombatState == null)
		{
			return;
		}

		List<CardModel> hand = PileType.Hand.GetPile(Owner).Cards.ToList();
		if (hand.Count == 0)
		{
			return;
		}

		Flash();
		await CardCmd.Discard(choiceContext, hand);
	}

	// “耗能为二的牌”：按牌的当前基础耗能（含升级、不含本回合等临时修正）判定为 2；
	// 再在当前费用上减 1（已有临时减费时不会反而加费）。
	public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
	{
		modifiedCost = originalCost;
		if (card.Owner != Owner
			|| card.EnergyCost.CostsX
			|| originalCost <= 0m
			|| card.EnergyCost.GetWithModifiers(CostModifiers.None) != 2)
		{
			return false;
		}

		modifiedCost = originalCost - 1m;
		return true;
	}
}

/// <summary>回合开始，所有敌人获得一点力量，每有一个敌人因此获得力量，我方所有成员便获得两点力量</summary>
public sealed partial class RzdiyHex047Rune : RzdiyHexBatchRune
{
	private const decimal EnemyStrengthGain = 1m;
	private const decimal AllyStrengthPerEnemy = 2m;


	protected override bool IsRoleAllowed(Player player) => IsNetworkMultiplayer();

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner
			|| Owner.Creature.IsDead
			|| Owner.Creature.CombatState is not HextechCombatState combatState
			|| CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}

		List<Creature> enemies = combatState.Enemies.Where(static enemy => enemy.IsAlive).ToList();
		if (enemies.Count == 0)
		{
			return;
		}

		int strengthened = 0;
		foreach (Creature enemy in enemies)
		{
			int before = enemy.GetPowerAmount<StrengthPower>();
			await PowerCmd.Apply<StrengthPower>(choiceContext, enemy, EnemyStrengthGain, Owner.Creature, null);
			if (enemy.GetPowerAmount<StrengthPower>() > before)
			{
				strengthened++;
			}
		}

		if (strengthened <= 0)
		{
			return;
		}

		decimal allyAmount = AllyStrengthPerEnemy * strengthened;
		// 2026-12-23 round155：“我方所有成员”包含所有玩家侧生物（含奥斯提等宠物/召唤物），不能只遍历 Players。
		List<Creature> allies = combatState.Allies
			.Where(static ally => ally != null && ally.IsAlive)
			.OrderBy(static ally => ally.IsPlayer ? ally.Player.NetId : 0UL)
			.ThenBy(static ally => ally.CombatId ?? uint.MaxValue)
			.ToList();
		Flash(allies);
		foreach (Creature ally in allies)
		{
			try
			{
				await PowerCmd.Apply<StrengthPower>(choiceContext, ally, allyAmount, Owner.Creature, null);
			}
			catch (Exception ex)
			{
				HextechLog.Warn("RzdiyHex047", $"all-ally Strength apply failed: source={Owner.NetId} target={ally.CombatId} amount={allyAmount} error={ex.GetType().Name}: {ex.Message}");
			}
		}
	}
}

/// <summary>拾起时，将你的打击全部替换为球状闪电，防御全部替换为充电</summary>
public sealed partial class RzdiyHex049Rune : RzdiyHexBatchRune
{
	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<BallLightning>(),
		HoverTipFactory.FromCard<ChargeBattery>()
	];

	protected override bool IsRoleAllowed(Player player) => IsDefectPlayer(player) && player.RunState.CurrentActIndex == 0;

	public override async Task AfterObtained()
	{
		// round136：跨角色获取时「每个角色的牌标签不同」——不能只认 CardTag.Strike/Defend，
		// 再兜底认原版基础打击/防御的 ModelId（STRIKE_IRONCLAD / DEFEND_FOOL 等）并保留已升级等级。
		List<CardModel> cards = Owner.Deck.Cards
			.Where(static card => card.IsTransformable && (IsStrikeTarget(card) || IsDefendTarget(card)))
			.ToList();
		if (cards.Count == 0)
		{
			return;
		}

		List<CardTransformation> transformations = cards
			.Select(card =>
			{
				CardModel replacement = IsStrikeTarget(card)
					? Owner.RunState.CreateCard<BallLightning>(Owner)
					: Owner.RunState.CreateCard<ChargeBattery>(Owner);
				return CardTransformUpgradeHelper.CreateFixedReplacementTransformation(card, replacement);
			})
			.ToList();
		Flash();
		HextechLog.Info("Rzdiy049", $"transform targets={cards.Count} (strike={cards.Count(IsStrikeTarget)}, defend={cards.Count(IsDefendTarget)}), owner={Owner.Character.Id.Entry}");
		await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout);
	}

	private static bool IsStrikeTarget(CardModel card)
	{
		return card.Tags.Contains(CardTag.Strike)
			|| card.Id.Entry.StartsWith("STRIKE_", StringComparison.Ordinal);
	}

	private static bool IsDefendTarget(CardModel card)
	{
		return card.Tags.Contains(CardTag.Defend)
			|| card.Id.Entry.StartsWith("DEFEND_", StringComparison.Ordinal);
	}
}

/// <summary>获得集中时多获得一点，失去集中时少失去一点</summary>
public sealed partial class RzdiyHex050Rune : RzdiyHexBatchRune
{

	protected override bool IsRoleAllowed(Player player) => IsDefectPlayer(player);

	// 集中都经 PowerCmd.Apply / ModifyAmount 施加，正负偏移都会走 TryModifyPowerAmountReceived：
	// 金额 +1 让“获得”多 1 点；对负偏移同样 +1，则绝对值的“失去”少 1 点。
	public override bool TryModifyPowerAmountReceived(
		PowerModel canonicalPower,
		Creature target,
		decimal amount,
		Creature? applier,
		out decimal modifiedAmount)
	{
		modifiedAmount = amount;
		if (canonicalPower is not FocusPower || target != Owner.Creature || amount == 0m)
		{
			return false;
		}

		modifiedAmount = amount + 1m;
		return true;
	}
}
