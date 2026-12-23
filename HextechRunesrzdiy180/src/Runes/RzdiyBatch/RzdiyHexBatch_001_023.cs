using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Potions;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Saves;

namespace HextechRunes;

/// <summary>本批次（001–023）内部共用的私有小工具，不对外暴露。</summary>
internal static class RzdiyHexBatch001_023_Helper
{
	internal static List<Player> OtherAlivePlayers(Player owner)
	{
		return owner.RunState.Players
			.Where(player => player != owner && player.Creature != null && player.Creature.IsAlive)
			.OrderBy(static player => player.NetId)
			.ToList();
	}

	internal static async Task<CardModel?> CreateAndAutoPlay<T>(
		Player owner,
		PlayerChoiceContext choiceContext,
		Creature? target = null,
		bool upgraded = false,
		bool exhaustAfterPlay = false)
		where T : CardModel
	{
		if (owner.Creature.IsDead || owner.Creature.CombatState is not HextechCombatState combatState)
		{
			return null;
		}

		CardModel card = combatState.CreateCard<T>(owner);
		if (upgraded)
		{
			CardCmd.Upgrade(card, CardPreviewStyle.None);
		}

		if (exhaustAfterPlay)
		{
			card.ExhaustOnNextPlay = true;
		}

		await CardCmd.AutoPlay(choiceContext, card, target);
		return card;
	}

	internal static Creature? PickAutoPlayTarget(Player owner, CardModel card, params string?[] saltParts)
	{
		if (owner.Creature.CombatState is not HextechCombatState combatState)
		{
			return null;
		}

		RunState runState = (RunState)owner.RunState;
		if (card.TargetType == TargetType.AnyEnemy)
		{
			List<Creature> enemies = combatState.HittableEnemies.Where(static enemy => enemy.IsAlive).ToList();
			if (enemies.Count == 0)
			{
				return null;
			}

			return HextechStableRandom.Pick(enemies, runState, static enemy => enemy.CombatId?.ToString() ?? "", saltParts);
		}

		if (card.TargetType is TargetType.AnyAlly or TargetType.AnyPlayer)
		{
			List<Creature> candidates = combatState.Players
				.Where(player => player.Creature != null && player.Creature.IsAlive && (card.TargetType == TargetType.AnyPlayer || player != owner))
				.OrderBy(static player => player.NetId)
				.Select(static player => player.Creature)
				.ToList();
			if (candidates.Count == 0)
			{
				return null;
			}

			return HextechStableRandom.Pick(candidates, runState, static creature => creature.CombatId?.ToString() ?? "", saltParts);
		}

		return null;
	}
}

/// <summary>获得一张耗尽（耗尽能耗减一，同其它蓝色塔一移植，括号内容不显示）</summary>
public sealed partial class RzdiyHex001Rune : RzdiyHexBatchRune
{
	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<RzdiyConsumeCard>()
	];

	protected override bool IsRoleAllowed(Player player) => IsDefectPlayer(player);

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<RzdiyConsumeCard>(1);
	}
}

/// <summary>战斗开始时，打出肉盾，回合结束时，打出巨像并将其消耗</summary>
public sealed partial class RzdiyHex002Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Tank>(),
		HoverTipFactory.FromCard<Colossus>()
	];
	private bool _startedThisCombat;

	protected override bool IsRoleAllowed(Player player) => IsNetworkMultiplayer() && IsIroncladPlayer(player);

	public override Task BeforeCombatStart()
	{
		_startedThisCombat = false;
		return Task.CompletedTask;
	}

	// 「战斗开始时自动打出」按本模组既定口径挂持有者首回合开始（此时牌堆/能量/出牌管线已就绪，
	// 也避免在 BeforeCombatStart 里打出被随后的能量重置覆盖）。每场战斗只触发一次。
	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (_startedThisCombat || player != Owner || Owner.Creature.IsDead || Owner.Creature.CombatState == null)
		{
			return;
		}

		_startedThisCombat = true;
		Flash();
		await RzdiyHexBatch001_023_Helper.CreateAndAutoPlay<Tank>(Owner, choiceContext);
	}

	public override async Task AfterTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side != Owner.Creature.Side || Owner.Creature.IsDead || Owner.Creature.CombatState == null)
		{
			return;
		}

		Flash();
		await RzdiyHexBatch001_023_Helper.CreateAndAutoPlay<Colossus>(Owner, choiceContext, exhaustAfterPlay: true);
	}
}

/// <summary>每当你获得格挡时，给与所有人（含奥斯提/宠物）1点临时敏捷和1点临时荆棘</summary>
public sealed partial class RzdiyHex003Rune : RzdiyHexBatchRune
{
	// 重入锁改 AsyncLocal：普通 bool 被并发 async 流共享，可能只在一端误抑制合法触发→不同步；
	// HextechScopedDepthGuard 的深度只在当前异步执行流可见，嵌套响应链共享、彼此并发不互相抑制。
	private static readonly HextechScopedDepthGuard ApplyGuard = new();

	protected override bool IsRoleAllowed(Player player) => IsNetworkMultiplayer() && IsSilentPlayer(player);

	public override async Task AfterBlockGained(Creature creature, decimal amount, ValueProp props, CardModel? cardSource)
	{
		if (ApplyGuard.IsActive
			|| creature != Owner.Creature
			|| amount <= 0m
			|| Owner.Creature.IsDead
			|| Owner.Creature.CombatState is not { } combatState)
		{
			return;
		}

		// 2026-12-23 round155：“所有人”包含所有玩家侧生物（含奥斯提等宠物/召唤物），不再只遍历 Players。
		List<Creature> targets = combatState.Allies
			.Where(static target => target != null && target.IsAlive)
			.OrderBy(static target => target.IsPlayer ? target.Player.NetId : 0UL)
			.ThenBy(static target => target.CombatId ?? uint.MaxValue)
			.ToList();
		if (targets.Count == 0)
		{
			return;
		}

		await ApplyGuard.RunAsync(async () =>
		{
			Flash(targets);
			foreach (Creature target in targets)
			{
				try
				{
					await PowerCmd.Apply<RzdiyHex003TemporaryDexterityPower>(target, 1m, Owner.Creature, cardSource);
					await PowerCmd.Apply<RzdiyHex003TemporaryThornsPower>(target, 1m, Owner.Creature, cardSource);
				}
				catch (Exception ex)
				{
					HextechLog.Warn("RzdiyHex003", $"all-ally dex/thorns apply failed: source={Owner.NetId} target={target.CombatId} error={ex.GetType().Name}: {ex.Message}");
				}
			}
		});
	}
}

/// <summary>「最佳队友（猎人）」给所有人的 1 点临时敏捷（来源显示为本海克斯）。</summary>
public sealed class RzdiyHex003TemporaryDexterityPower : TemporaryDexterityPower
{
	public override AbstractModel OriginModel => ModelDb.Relic<RzdiyHex003Rune>();

	// 原版 TemporaryDexterityPower 只在 participants.Contains(Owner) 时清除；玩家侧回合结束的 participants 只有玩家本体，
	// 不含奥斯提等宠物，因此给宠物挂的临时敏捷永远不会过期。宠物以主人的参与为准，在主人参与的玩家侧回合末清除。
	public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (participants.Contains(Owner))
		{
			await base.AfterSideTurnEnd(choiceContext, side, participants);
			return;
		}

		if (Owner.PetOwner?.Creature is not { } petOwnerCreature
			|| !participants.Contains(petOwnerCreature))
		{
			return;
		}

		Flash();
		await PowerCmd.Remove(this);
		await PowerCmd.Apply<DexterityPower>(choiceContext, Owner, -Amount, Owner, null);
	}
}

/// <summary>「最佳队友（猎人）」给所有人的 1 点临时荆棘（来源显示为本海克斯）。</summary>
public sealed class RzdiyHex003TemporaryThornsPower : TemporaryThornsPower
{
	public override AbstractModel OriginModel => ModelDb.Relic<RzdiyHex003Rune>();
}

/// <summary>战斗开始时，打出能量涌动，奇数回合结束时，随机对一位队友打出引火</summary>
public sealed partial class RzdiyHex004Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<EnergySurge>(),
		HoverTipFactory.FromCard<Ignition>()
	];
	private bool _startedThisCombat;
	private int _lastIgnitionRound = -1;

	protected override bool IsRoleAllowed(Player player) => IsNetworkMultiplayer() && IsDefectPlayer(player);

	public override Task BeforeCombatStart()
	{
		_startedThisCombat = false;
		_lastIgnitionRound = -1;
		return Task.CompletedTask;
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (_startedThisCombat || player != Owner || Owner.Creature.IsDead || Owner.Creature.CombatState == null)
		{
			return;
		}

		_startedThisCombat = true;
		Flash();
		await RzdiyHexBatch001_023_Helper.CreateAndAutoPlay<EnergySurge>(Owner, choiceContext);
	}

	public override async Task AfterTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side != Owner.Creature.Side
			|| Owner.Creature.IsDead
			|| Owner.Creature.CombatState is not HextechCombatState combatState
			|| combatState.RoundNumber % 2 != 1
			|| _lastIgnitionRound == combatState.RoundNumber)
		{
			return;
		}

		List<Player> teammates = RzdiyHexBatch001_023_Helper.OtherAlivePlayers(Owner);
		if (teammates.Count == 0)
		{
			return;
		}

		Player teammate = HextechStableRandom.Pick(
			teammates,
			(RunState)Owner.RunState,
			static player => HextechStableRandom.PlayerKey(player),
			"rzdiy-004-ignition",
			combatState.RoundNumber.ToString());
		_lastIgnitionRound = combatState.RoundNumber;
		Flash([teammate.Creature]);
		await RzdiyHexBatch001_023_Helper.CreateAndAutoPlay<Ignition>(Owner, choiceContext, teammate.Creature);
	}
}

/// <summary>战斗开始时，对所有队友打出一张慷慨捐助+，并将其消耗，回合开始时，随机生成一张联机无色牌并打出。</summary>
public sealed partial class RzdiyHex005Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Largesse>(upgrade: true)
	];
	private bool _startedThisCombat;

	protected override bool IsRoleAllowed(Player player) => IsNetworkMultiplayer() && IsRegentPlayer(player);

	public override Task BeforeCombatStart()
	{
		_startedThisCombat = false;
		return Task.CompletedTask;
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner || Owner.Creature.IsDead || Owner.Creature.CombatState is not HextechCombatState combatState)
		{
			return;
		}

		if (!_startedThisCombat)
		{
			_startedThisCombat = true;
			List<Player> teammates = RzdiyHexBatch001_023_Helper.OtherAlivePlayers(Owner);
			if (teammates.Count > 0)
			{
				Flash(teammates.Select(static teammate => teammate.Creature));
				foreach (Player teammate in teammates)
				{
					try
					{
						await RzdiyHexBatch001_023_Helper.CreateAndAutoPlay<Largesse>(
							Owner,
							choiceContext,
							teammate.Creature,
							upgraded: true,
							exhaustAfterPlay: true);
					}
					catch (Exception ex)
					{
						HextechLog.Warn("RzdiyHex005", $"Largesse auto-play failed: source={Owner.NetId} target={teammate.NetId} error={ex.GetType().Name}: {ex.Message}");
					}
				}
			}
		}

		await PlayRandomMultiplayerColorlessAsync(choiceContext, combatState);
	}

	private async Task PlayRandomMultiplayerColorlessAsync(PlayerChoiceContext choiceContext, HextechCombatState combatState)
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		// 「联机无色牌」= 无色牌池里只能联机使用的那些牌（MultiplayerConstraint = MultiplayerOnly）。
		IEnumerable<CardModel> candidates = ModelDb.CardPool<ColorlessCardPool>()
			.GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint)
			.Where(static card => card.MultiplayerConstraint == CardMultiplayerConstraint.MultiplayerOnly);
		List<CardModel> pool = BuildStableCombatGenerationPool(candidates);
		if (pool.Count == 0)
		{
			return;
		}

		string turnKey = (Owner.PlayerCombatState?.TurnNumber ?? 0).ToString();
		CardModel? card = PickStableGeneratedCard(combatState, pool, "rzdiy-005-colorless", turnKey);
		if (card == null)
		{
			return;
		}

		Creature? target = RzdiyHexBatch001_023_Helper.PickAutoPlayTarget(Owner, card, "rzdiy-005-colorless-target", turnKey);
		Flash();
		await CardCmd.AutoPlay(choiceContext, card, target);
	}
}

/// <summary>战斗开始时，打出一张骸骨军团，一张彼岸一瞥+，若自身生命值小于一半，则再打出一张骸骨军团+</summary>
/// 2026-12-22 round128：低于半血追加的 LegionOfBone 改为升级版（+），并补 LegionOfBone+ hover。
public sealed partial class RzdiyHex006Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<LegionOfBone>(),
		HoverTipFactory.FromCard<LegionOfBone>(upgrade: true),
		HoverTipFactory.FromCard<GlimpseBeyond>(upgrade: true)
	];
	private bool _startedThisCombat;

	protected override bool IsRoleAllowed(Player player) => IsNetworkMultiplayer() && IsNecrobinderPlayer(player);

	public override Task BeforeCombatStart()
	{
		_startedThisCombat = false;
		return Task.CompletedTask;
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (_startedThisCombat || player != Owner || Owner.Creature.IsDead || Owner.Creature.CombatState == null)
		{
			return;
		}

		_startedThisCombat = true;
		Flash();
		await RzdiyHexBatch001_023_Helper.CreateAndAutoPlay<LegionOfBone>(Owner, choiceContext);
		await RzdiyHexBatch001_023_Helper.CreateAndAutoPlay<GlimpseBeyond>(Owner, choiceContext, upgraded: true);
		if (Owner.Creature.CurrentHp * 2 < Owner.Creature.MaxHp)
		{
			// round128：生命低于一半的追加张为 骸骨军团+（升级版）。
			await RzdiyHexBatch001_023_Helper.CreateAndAutoPlay<LegionOfBone>(Owner, choiceContext, upgraded: true);
		}
	}
}

/// <summary>将三张伤口加入你的牌组，能量上限+1</summary>
public sealed partial class RzdiyHex007Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Wound>()
	];
	protected override bool IsRoleAllowed(Player player) => IsIroncladPlayer(player);

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<Wound>(3);
	}

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return player == Owner ? amount + 1m : amount;
	}
}

/// <summary>战斗开始时，你每有20点已损失的生命值，获得一点敏捷</summary>
public sealed partial class RzdiyHex008Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task BeforeCombatStart()
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		int lostHp = Owner.Creature.MaxHp - Owner.Creature.CurrentHp;
		int dexterity = lostHp / 20;
		if (dexterity <= 0)
		{
			return;
		}

		Flash();
		await PowerCmd.Apply<DexterityPower>(Owner.Creature, dexterity, Owner.Creature, null);
	}
}

/// <summary>获得两个手摇鼓（塔一观者遗物，参考并搜索对应遗物图与神格效果与外形图，一比一复刻，括号内容不显示）</summary>
public sealed partial class RzdiyHex009Rune : RzdiyHexBatchRune
{

	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Flash();
		for (int i = 0; i < 2; i++)
		{
			RelicModel damaru = ModelDb.Relic<RzdiyDamaruRelic>().ToMutable();
			SaveManager.Instance.MarkRelicAsSeen(damaru);
			await RelicCmd.Obtain(damaru, Owner);
		}
	}
}

/// <summary>移除该海克斯，挑选一个本局游戏解锁的海克斯并获得（棱彩一页、黄金一页、白银一页）</summary>
public sealed partial class RzdiyHex010Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Player owner = Owner;
		RunState runState = (RunState)owner.RunState;
		IReadOnlyList<RzdiyHex010SelectionBridge.RzdiyHex010RarityPage> pages = RzdiyHex010SelectionBridge.BuildRarityPages(owner, runState);
		List<RelicModel> options = pages.SelectMany(static page => page.Options).ToList();
		if (pages.Count == 0 || options.Count == 0)
		{
			HextechRunesrzdiy180.PackLog.Warn("RzdiyHex010", "No selectable rune pool for three-page selection; effect skipped.");
			return;
		}

		Flash();
		await RelicCmd.Remove(this);
		try
		{
			// 死亡证明新效果：移除自身，打开棱彩/黄金/白银三页自选，选 1 个本局解锁的海克斯并获得。
			RelicModel? selected = await RzdiyHex010SelectionBridge.SelectPrismaticRuneAsync(owner, runState, options, pages);
			if (selected != null)
			{
				await RelicCmd.Obtain(selected, owner);
			}
		}
		catch (Exception ex)
		{
			HextechRunesrzdiy180.PackLog.Warn("RzdiyHex010", $"Three-page selection failed: {ex.GetType().Name}: {ex.Message}");
		}
	}
}

/// <summary>选择任意张卡，将其变化为两张同样的随机同稀有度卡</summary>
public sealed partial class RzdiyHex011Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		List<CardModel> candidates = Owner.Deck.Cards
			.Where(static card => card.IsTransformable && HasSameRarityTargets(card))
			.ToList();
		if (candidates.Count == 0)
		{
			return;
		}

		IEnumerable<CardModel> selected = await CardSelectCmd.FromDeckGeneric(
			Owner,
			new CardSelectorPrefs(CardSelectorPrefs.TransformSelectionPrompt, 0, candidates.Count)
			{
				Cancelable = true,
				RequireManualConfirmation = true
			},
			candidate => candidates.Contains(candidate));

		List<CardTransformation> transformations = [];
		foreach (CardModel card in selected)
		{
			List<CardModel> options = GetSameRarityTargets(card);
			if (options.Count == 0)
			{
				continue;
			}

			// 同稀有度随机一张（稳定随机，各端一致）；用显式 CardTransformation，兼容 Basic 等
			// CreateStableOptionTransformation 内部只允许 Common/Uncommon/Rare 的过滤。
			CardModel canonicalReplacement = HextechStableRandom.Pick(
				options,
				(RunState)Owner.RunState,
				HextechStableRandom.CardKey,
				"rzdiy-011-fission",
				HextechStableRandom.PlayerKey(Owner),
				transformations.Count.ToString(),
				HextechStableRandom.CardKey(card));
			CardModel replacement = Owner.RunState.CreateCard(canonicalReplacement, Owner);
			CardTransformUpgradeHelper.PreserveUpgradeLevel(card, replacement);
			transformations.Add(new CardTransformation(card, replacement));
		}

		if (transformations.Count == 0)
		{
			return;
		}

		Flash();
		IEnumerable<CardPileAddResult> results = await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout);
		foreach (CardPileAddResult result in results.Where(static result => result.success).ToList())
		{
			CardModel replacement = result.cardAdded;
			if (replacement == null)
			{
				continue;
			}

			// 「两张同样的」：变化得到第一张后，再给同一张卡各加一份相同升级等级的复制品。
			CardModel copy = Owner.RunState.CreateCard(replacement.CanonicalInstance, Owner);
			CardTransformUpgradeHelper.PreserveUpgradeLevel(replacement, copy);
			SaveManager.Instance.MarkCardAsSeen(copy);
			await CardPileCmd.Add(copy, PileType.Deck);
		}
	}

	// 「随机同稀有度卡」= 该玩家可用的角色卡池 + 无色池里同稀有度的所有候选（排除原牌本身）。
	private static List<CardModel> GetSameRarityTargets(CardModel card)
	{
		Player owner = card.Owner;
		IEnumerable<CardModel> pool = owner.Character.CardPool
			.GetUnlockedCards(owner.UnlockState, owner.RunState.CardMultiplayerConstraint)
			.Concat(ModelDb.CardPool<ColorlessCardPool>()
				.GetUnlockedCards(owner.UnlockState, owner.RunState.CardMultiplayerConstraint));
		return pool
			.Where(candidate => candidate.Rarity == card.Rarity && candidate.Id != card.Id)
			.Distinct()
			.OrderBy(HextechStableRandom.CardKey, StringComparer.Ordinal)
			.ToList();
	}

	private static bool HasSameRarityTargets(CardModel card)
	{
		return GetSameRarityTargets(card).Count > 0;
	}
}

/// <summary>你战斗掉落以及商店售卖的所有药剂，都会是混沌药剂。</summary>
public sealed partial class RzdiyHex012Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override bool TryModifyRewards(Player player, List<Reward> rewards, AbstractRoom? room)
	{
		if (player != Owner || rewards.Count == 0)
		{
			return false;
		}

		bool modified = false;
		for (int i = 0; i < rewards.Count; i++)
		{
			if (rewards[i] is not PotionReward)
			{
				continue;
			}

			rewards[i] = new PotionReward(ModelDb.Potion<EntropicBrew>().ToMutable(), player);
			modified = true;
		}

		if (modified)
		{
			Flash();
		}

		return modified;
	}

	private static void ReplaceWithChaosPotion(MerchantPotionEntry entry)
	{
		try
		{
			FieldInfo? modelField = typeof(MerchantPotionEntry)
				.GetFields(BindingFlags.Instance | BindingFlags.NonPublic)
				.FirstOrDefault(static field => field.FieldType == typeof(PotionModel));
			if (modelField == null)
			{
				return;
			}

			PotionModel potion = ModelDb.Potion<EntropicBrew>().ToMutable();
			modelField.SetValue(entry, potion);
			entry.CalcCost();
			SaveManager.Instance.MarkPotionAsSeen(potion);
		}
		catch (Exception ex)
		{
			HextechRunesrzdiy180.PackLog.Warn("RzdiyHex012", $"Shop potion replacement failed: {ex.GetType().Name}: {ex.Message}");
		}
	}

	// 原版 MerchantInventory.CreateForNormalMerchant 是公开入口，造完货架（Setup 已分配 Id/事件）后
	// 把药水条目的 Model 换成混沌药水。仅当该玩家持有本海克斯时生效，不触碰其他玩家/其他局。
	[HarmonyPatch(typeof(MerchantInventory), nameof(MerchantInventory.CreateForNormalMerchant), typeof(Player))]
	[HextechPatch("rune.rzdiy-012.chaos-shop-potions", "谜之药剂", Rune = typeof(RzdiyHex012Rune))]
	private static class ChaosShopPotionsPatch
	{
		[HarmonyPostfix]
		private static void Postfix(Player player, MerchantInventory __result)
		{
			if (player.GetRelic<RzdiyHex012Rune>() == null || __result == null)
			{
				return;
			}

			foreach (MerchantPotionEntry entry in __result.PotionEntries)
			{
				ReplaceWithChaosPotion(entry);
			}
		}
	}

	// 买走药水后原版会 RestockAfterPurchase → FillSlot 重新随机；这里再换回混沌药水。
	[HarmonyPatch(typeof(MerchantPotionEntry), "RestockAfterPurchase", typeof(MerchantInventory))]
	[HextechPatch("rune.rzdiy-012.chaos-shop-restock", "谜之药剂", Rune = typeof(RzdiyHex012Rune))]
	private static class ChaosShopRestockPatch
	{
		[HarmonyPostfix]
		private static void Postfix(MerchantPotionEntry __instance)
		{
			if (__instance.Player?.GetRelic<RzdiyHex012Rune>() == null)
			{
				return;
			}

			ReplaceWithChaosPotion(__instance);
		}
	}

	// 闪电战（Blitz）商店的「药剂」条目：原版当场构造 2 个随机 PotionReward 并 OfferCustom。
	[HarmonyPatch(typeof(BlitzMerchantPotionsEntry), "OnTrySelect")]
	[HextechPatch("rune.rzdiy-012.chaos-blitz-potions", "谜之药剂", Rune = typeof(RzdiyHex012Rune))]
	private static class ChaosBlitzPotionsPatch
	{
		[HarmonyPrefix]
		private static bool Prefix(BlitzMerchantPotionsEntry __instance, ref Task<bool> __result)
		{
			if (__instance.Player?.GetRelic<RzdiyHex012Rune>() == null)
			{
				return true;
			}

			__result = OfferChaosPotionsAsync(__instance.Player);
			return false;
		}

		private static async Task<bool> OfferChaosPotionsAsync(Player player)
		{
			List<Reward> rewards = [];
			await PlayerCmd.GainMaxPotionCount(1, player);
			for (int i = 0; i < 2; i++)
			{
				rewards.Add(new PotionReward(ModelDb.Potion<EntropicBrew>().ToMutable(), player).SetRng(player.PlayerRng.Shops));
			}

			await RewardsCmd.OfferCustom(player, rewards);
			return true;
		}
	}
}

/// <summary>将你的所有打击变化为刮削</summary>
public sealed partial class RzdiyHex013Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Scrape>()
	];
	protected override bool IsRoleAllowed(Player player) => IsSilentPlayer(player);

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		List<CardModel> strikes = Owner.Deck.Cards
			.Where(static card => card.IsTransformable && card.IsBasicStrikeOrDefend && card.Type == CardType.Attack)
			.ToList();
		if (strikes.Count == 0)
		{
			return;
		}

		List<CardTransformation> transformations = strikes
			.Select(card => CardTransformUpgradeHelper.CreateFixedReplacementTransformation(
				card,
				Owner.RunState.CreateCard<Scrape>(Owner)))
			.ToList();
		Flash();
		await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout);
	}
}

/// <summary>获得先制打击+，雕琢打击+，陨石打击+</summary>
public sealed partial class RzdiyHex014Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<LeadingStrike>(upgrade: true),
		HoverTipFactory.FromCard<SculptingStrike>(upgrade: true),
		HoverTipFactory.FromCard<MeteorStrike>(upgrade: true)
	];
	protected override bool IsRoleAllowed(Player player) => IsIroncladPlayer(player);

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<LeadingStrike>(1, static card => CardCmd.Upgrade(card, CardPreviewStyle.None));
		await AddCardCopiesToDeckOrHand<SculptingStrike>(1, static card => CardCmd.Upgrade(card, CardPreviewStyle.None));
		await AddCardCopiesToDeckOrHand<MeteorStrike>(1, static card => CardCmd.Upgrade(card, CardPreviewStyle.None));
	}
}

/// <summary>将你的任意张技能牌变化为添柴</summary>
public sealed partial class RzdiyHex015Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Stoke>()
	];
	protected override bool IsRoleAllowed(Player player) => IsRegentPlayer(player);

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		List<CardModel> skills = Owner.Deck.Cards
			.Where(static card => card.IsTransformable && HextechCardEffectTypes.IsSkillForEffects(card))
			.ToList();
		if (skills.Count == 0)
		{
			return;
		}

		IEnumerable<CardModel> selected = await CardSelectCmd.FromDeckGeneric(
			Owner,
			new CardSelectorPrefs(CardSelectorPrefs.TransformSelectionPrompt, 0, skills.Count)
			{
				Cancelable = true,
				RequireManualConfirmation = true
			},
			candidate => skills.Contains(candidate));
		List<CardTransformation> transformations = selected
			.Select(card => CardTransformUpgradeHelper.CreateFixedReplacementTransformation(
				card,
				Owner.RunState.CreateCard<Stoke>(Owner)))
			.ToList();
		if (transformations.Count == 0)
		{
			return;
		}

		Flash();
		await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout);
	}
}

/// <summary>将你的所有打击变化为迫降</summary>
public sealed partial class RzdiyHex016Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<CrashLanding>()
	];
	protected override bool IsRoleAllowed(Player player) => IsRegentPlayer(player);

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		List<CardModel> strikes = Owner.Deck.Cards
			.Where(static card => card.IsTransformable && card.IsBasicStrikeOrDefend && card.Type == CardType.Attack)
			.ToList();
		if (strikes.Count == 0)
		{
			return;
		}

		List<CardTransformation> transformations = strikes
			.Select(card => CardTransformUpgradeHelper.CreateFixedReplacementTransformation(
				card,
				Owner.RunState.CreateCard<CrashLanding>(Owner)))
			.ToList();
		Flash();
		await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout);
	}
}

/// <summary>你每打出一张能力牌，恢复两点生命</summary>
public sealed partial class RzdiyHex017Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Card.Owner != Owner || cardPlay.Card.Type != CardType.Power || Owner.Creature.IsDead)
		{
			return;
		}

		Flash();
		await CreatureCmd.Heal(Owner.Creature, 2m);
	}
}

/// <summary>每回合你打出的第一张耗能 2 点或以上的攻击牌，会被连续打出两次，将死灵诅咒加入你的牌组（死灵诅咒是塔一诅咒，查询相关数值与效果和卡图并一比一复刻，括号内容不显示）</summary>
public sealed partial class RzdiyHex018Rune : RzdiyHexBatchRune
{
	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<RzdiyNecronomicurseCard>()
	];

	private bool _triggeredThisTurn;

	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<RzdiyNecronomicurseCard>(1);
	}

	public override Task BeforeCombatStart()
	{
		_triggeredThisTurn = false;
		UpdateTurnScopedStateIdentity();
		return Task.CompletedTask;
	}

	private void ResetTurnScopedTrigger() => _triggeredThisTurn = false;

	// 与官方「每回合第一张」重放类符文同口径：EnsureTurnScopedStateCurrent 按持有者
	// 的回合号（含额外回合）懒清零；ModifyCardPlayCount 可能被预测轮询多次，只读；
	// 真正消费标记放在 AfterModifyingCardPlayCount（每次真实出牌只触发一次）。
	public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount)
	{
		EnsureTurnScopedStateCurrent(ResetTurnScopedTrigger);
		if (_triggeredThisTurn || !IsOwnedAttack(card) || !IsOwnedCardWithEffectiveCostAtLeast(card, 2m))
		{
			return playCount;
		}

		return playCount + 1;
	}

	public override Task AfterModifyingCardPlayCount(CardModel card)
	{
		EnsureTurnScopedStateCurrent(ResetTurnScopedTrigger);
		if (IsOwnedAttack(card) && IsOwnedCardWithEffectiveCostAtLeast(card, 2m) && TryConsumeTurnProc(ref _triggeredThisTurn))
		{
			Flash();
		}

		return Task.CompletedTask;
	}
}

/// <summary>每当你摸到诅咒时获得12格挡</summary>
public sealed partial class RzdiyHex019Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
	{
		if (card.Owner != Owner || card.Type != CardType.Curse || Owner.Creature.IsDead || Owner.Creature.CombatState == null)
		{
			return;
		}

		Flash();
		await CreatureCmd.GainBlock(Owner.Creature, 12m, ValueProp.Unpowered, null);
	}
}

/// <summary>战斗开始时，牌组里每有一张诅咒，获得2点力量</summary>
public sealed partial class RzdiyHex020Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task BeforeCombatStart()
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		int curseCount = Owner.Deck.Cards.Count(static card => card.Type == CardType.Curse);
		if (curseCount <= 0)
		{
			return;
		}

		Flash();
		await PowerCmd.Apply<StrengthPower>(Owner.Creature, curseCount * 2m, Owner.Creature, null);
	}
}

/// <summary>寰宇之王（储君，棱彩）：你的职业牌可以变成其他职业的牌；回合结束时，变化你的所有手牌并升级，然后将其全部打出。</summary>
public sealed partial class RzdiyHex021Rune : RzdiyHexBatchRune
{
	private bool _resolvingEndTurn;

	protected override bool IsRoleAllowed(Player player) => IsRegentPlayer(player);

	public override async Task BeforeTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (_resolvingEndTurn
			|| side != Owner.Creature.Side
			|| Owner.Creature.IsDead
			|| Owner.Creature.CombatState is not HextechCombatState combatState
			|| CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}

		_resolvingEndTurn = true;
		try
		{
			List<CardModel> hand = PileType.Hand.GetPile(Owner).Cards.ToList();
			List<CardTransformation> transformations = [];
			for (int i = 0; i < hand.Count; i++)
			{
				CardModel original = hand[i];
				if (!CardTransformUpgradeHelper.CanTransformToRandomCardInCombatPiles(original))
				{
					continue;
				}

				try
				{
					IEnumerable<CardModel> options = GetTransformationOptionsForEndTurn(original);
					transformations.Add(CardTransformUpgradeHelper.CreateStableOptionTransformation(
						original,
						options,
						(RunState)Owner.RunState,
						"rdiy-021-transform",
						i));
				}
				catch (Exception ex)
				{
					HextechLog.Warn("Rzdiy021", $"Skipping transform for {original.Id.Entry}: {ex.GetType().Name}: {ex.Message}");
				}
			}

			if (transformations.Count > 0)
			{
				Flash();
				await CardCmd.Transform(transformations, null);
			}

			List<CardModel> handAfterTransform = PileType.Hand.GetPile(Owner).Cards.ToList();
			foreach (CardModel card in handAfterTransform)
			{
				if (card.IsUpgradable)
				{
					CardCmd.Upgrade(card, CardPreviewStyle.None);
				}
			}

			for (int i = 0; i < handAfterTransform.Count; i++)
			{
				if (CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
				{
					break;
				}

				CardModel card = handAfterTransform[i];
				if (card.Pile?.Type != PileType.Hand)
				{
					continue;
				}

				Creature? target = RzdiyHexBatch001_023_Helper.PickAutoPlayTarget(
					Owner,
					card,
					"rdiy-021-autoplay-target",
					combatState.RoundNumber.ToString(),
					i.ToString());
				await CardCmd.AutoPlay(choiceContext, card, target);
			}
		}
		catch (Exception ex)
		{
			HextechLog.Warn("Rzdiy021", $"End-turn transform/autoplay failed: {ex.GetType().Name}: {ex.Message}");
		}
		finally
		{
			_resolvingEndTurn = false;
		}
	}

	// 只在本符文自己的「回合结束时变化手牌」中使用全职业候选池，不修改 CardFactory 全局候选（避免影响其它卡牌的变化效果）。
	private IEnumerable<CardModel> GetTransformationOptionsForEndTurn(CardModel original)
	{
		if (!IsCharacterCard(original))
		{
			return CardFactory.GetDefaultTransformationOptions(original, true);
		}

		// 「你的职业牌可以变成其他职业的牌」：职业牌的变化候选取所有角色池，按原版变化过滤条件筛选。
		IEnumerable<CardModel> candidates = ModelDb.AllCharacters
			.SelectMany(character => character.CardPool.GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint));
		if (original.Rarity is not (CardRarity.Status or CardRarity.Curse))
		{
			candidates = candidates.Where(static card => card.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare);
		}

		candidates = candidates.Where(static card => card.CanBeGeneratedInCombat);
		candidates = candidates.Where(card => card.Id != original.Id && card.IsAllowedInRun(Owner.RunState));
		return candidates.DistinctBy(static card => card.Id);
	}

	private static bool IsCharacterCard(CardModel card)
	{
		return card.Pool is { } pool && ModelDb.AllCharacters.Any(character => character.CardPool == pool);
	}
}

/// <summary>你的欺凌会额外给予目标敌人造成伤害值一半的易伤层数，拾起时将一张欺凌加入牌组</summary>
public sealed partial class RzdiyHex022Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Bully>()
	];
	// AsyncLocal 重入闸：防止本次施加的易伤本身再次触发 AfterDamageGiven；并发事件不互相抑制。
	private static readonly HextechScopedDepthGuard VulnerableApplyGuard = new();

	protected override bool IsRoleAllowed(Player player) => IsIroncladPlayer(player);

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<Bully>(1);
	}

	public override async Task AfterDamageGiven(
		PlayerChoiceContext choiceContext,
		Creature? dealer,
		DamageResult result,
		ValueProp props,
		Creature target,
		CardModel? cardSource)
	{
		if (VulnerableApplyGuard.IsActive
			|| Owner.Creature.IsDead
			|| target.Side != CombatSide.Enemy
			|| cardSource is not Bully
			|| cardSource.Owner != Owner
			|| !IsDamageFromOwner(dealer, cardSource))
		{
			return;
		}

		int vulnerable = result.TotalDamage / 2;
		if (vulnerable <= 0 || !target.IsAlive)
		{
			return;
		}

		await VulnerableApplyGuard.RunAsync(async () =>
		{
			Flash([target]);
			await PowerCmd.Apply<VulnerablePower>(choiceContext, target, vulnerable, Owner.Creature, cardSource);
		});
	}
}

/// <summary>获得一张勤学精进</summary>
public sealed partial class RzdiyHex023Rune : RzdiyHexBatchRune
{
	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<RzdiyLessonLearnedCard>()
	];

	protected override bool IsRoleAllowed(Player player) => !IsNetworkMultiplayer();

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<RzdiyLessonLearnedCard>(1);
	}
}
