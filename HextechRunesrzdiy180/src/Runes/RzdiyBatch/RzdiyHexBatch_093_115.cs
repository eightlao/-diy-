using System.Reflection;
using System.Runtime.CompilerServices;
using Godot;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.CardRewardAlternatives;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;

namespace HextechRunes;

/// <summary>你的中毒改为3倍灾厄</summary>
public sealed partial class RzdiyHex098Rune : RzdiyHexBatchRune
{
	private readonly List<(Creature Target, decimal Amount)> _pendingPoisonConversions = [];

	protected override bool IsRoleAllowed(Player player) => IsSilentPlayer(player);

	// 在"中毒的数值被接收前"截住：把这次中毒改成 0，再在修改后钩子里立刻对同一目标施加 3 倍灾厄。
	// 这样敌人从头到尾不会真的获得这次中毒，也不会有中毒跳伤/减层，等价于把"你的中毒"替换成"3 倍灾厄"。
	public override bool TryModifyPowerAmountReceived(PowerModel canonicalPower, Creature target, decimal amount, Creature? applier, out decimal modifiedAmount)
	{
		modifiedAmount = amount;
		if (RzdiyHex097098Compatibility.IsConverting)
		{
			return false;
		}
		if (Owner.Creature.IsDead
			|| canonicalPower is not PoisonPower
			|| target.Side != CombatSide.Enemy
			|| target.IsDead
			|| applier != Owner.Creature
			|| amount <= 0m)
		{
			return false;
		}

		_pendingPoisonConversions.Add((target, amount));
		modifiedAmount = 0m;
		return true;
	}

	public override async Task AfterModifyingPowerAmountReceived(PowerModel power)
	{
		if (power is not PoisonPower || _pendingPoisonConversions.Count == 0)
		{
			return;
		}

		(Creature Target, decimal Amount) pending = _pendingPoisonConversions[^1];
		_pendingPoisonConversions.RemoveAt(_pendingPoisonConversions.Count - 1);
		if (pending.Target.IsDead)
		{
			return;
		}

		Flash([pending.Target]);
		using (RzdiyHex097098Compatibility.BeginConversion())
		{
			await PowerCmd.Apply<DoomPower>(null, pending.Target, pending.Amount * 3m, Owner.Creature, null);
		}
	}
}



/// <summary>随机删除10张未升级的牌</summary>
public sealed partial class RzdiyHex099Rune : RzdiyHexBatchRune
{
	public override bool HasUponPickupEffect => true;

	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task AfterObtained()
	{
		List<CardModel> candidates = Owner.Deck.Cards
			.Where(static card => card.IsRemovable && card.CurrentUpgradeLevel == 0)
			.ToList();
		if (candidates.Count == 0)
		{
			return;
		}

		List<CardModel> selected = HextechStableRandom.PickDistinct(
			candidates,
			Math.Min(10, candidates.Count),
			(RunState)Owner.RunState,
			HextechStableRandom.CardKey,
			"rdiy-099-scrap",
			HextechStableRandom.PlayerKey(Owner));
		if (selected.Count == 0)
		{
			return;
		}

		Flash();
		await CardPileCmd.RemoveFromDeck(selected, showPreview: false);
	}
}

/// <summary>第一回合开始时少抽三张，回合开始时额外获得一点能量</summary>
public sealed partial class RzdiyHex100Rune : RzdiyHexBatchRune
{
	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new CardsVar(3),
		new EnergyVar(1)
	];

	protected override bool IsRoleAllowed(Player player) => true;

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return player == Owner ? amount + DynamicVars.Energy.BaseValue : amount;
	}

	public override decimal ModifyHandDraw(Player player, decimal count)
	{
		if (player != Owner || !IsOwnersFirstTurn)
		{
			return count;
		}

		return Math.Max(0m, count - DynamicVars.Cards.BaseValue);
	}
}

/// <summary>战斗结束时受到15点伤害，回合开始时额外获得一点能量</summary>
public sealed partial class RzdiyHex101Rune : RzdiyHexBatchRune
{
	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DynamicVar("CombatEndDamage", 15m),
		new EnergyVar(1)
	];

	protected override bool IsRoleAllowed(Player player) => true;

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return player == Owner ? amount + DynamicVars.Energy.BaseValue : amount;
	}

	// 必须在 Player.AfterCombatEnd() 清空格挡之前结算（AfterCombatVictory 已经晚了）：
	// EndCombatInternal → Hook.AfterCombatEnd → room.OnCombatEnded → player.AfterCombatEnd()（LoseBlockInternal 清零）
	// → Hook.AfterCombatVictory。所以这里用 AfterCombatEnd，且只带 Unpowered（不写 Unblockable）→ 15 点伤害可被格挡。
	public override async Task AfterCombatEnd(CombatRoom room)
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		Flash([Owner.Creature]);
		await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), Owner.Creature, DynamicVars["CombatEndDamage"].BaseValue, ValueProp.Unpowered, null, null);
	}
}

/// <summary>回合开始时，往手牌加入一张粘液，回合开始时额外获得一点能量</summary>
public sealed partial class RzdiyHex102Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Slimed>()
	];
	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new EnergyVar(1)
	];

	protected override bool IsRoleAllowed(Player player) => IsDefectPlayer(player);

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return player == Owner ? amount + DynamicVars.Energy.BaseValue : amount;
	}

	public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, HextechCombatState combatState)
	{
		if (player != Owner || Owner.Creature.IsDead)
		{
			return;
		}

		CardModel slimed = combatState.CreateCard<Slimed>(Owner);
		await HextechCardGeneration.AddGeneratedCardToCombat(slimed, PileType.Hand, addedByPlayer: true);
	}
}

/// <summary>在可以打出的情况下，你必须优先打出稀有度更高的牌，回合开始时额外获得一点能量</summary>
public sealed partial class RzdiyHex103Rune : RzdiyHexBatchRune
{
	[ThreadStatic]
	private static bool _evaluatingPriority;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new EnergyVar(1)
	];

	protected override bool IsRoleAllowed(Player player) => IsRegentPlayer(player);

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return player == Owner ? amount + DynamicVars.Energy.BaseValue : amount;
	}

	// "在可以打出的情况下" 用原版 CanPlay() 判断（它本身也走 ShouldPlay 钩子，用静态递归守卫避免自递归）。
	public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType)
	{
		// 只约束玩家手动选牌（CanPlay 用 AutoPlayType.None 询问）；自动打出不受"优先"限制。
		if (_evaluatingPriority
			|| autoPlayType != AutoPlayType.None
			|| card.Owner != Owner
			|| Owner.Creature.IsDead
			|| card.Pile is not { Type: PileType.Hand })
		{
			return true;
		}

		_evaluatingPriority = true;
		try
		{
			int rank = (int)card.Rarity;
			foreach (CardModel other in PileType.Hand.GetPile(Owner).Cards)
			{
				if (ReferenceEquals(other, card) || (int)other.Rarity <= rank)
				{
					continue;
				}

				if (other.CanPlay())
				{
					return false;
				}
			}

			return true;
		}
		finally
		{
			_evaluatingPriority = false;
		}
	}

}

/// <summary>拾起时，随机为你的一半卡牌添加虚无，回合开始时额外获得一点能量</summary>
public sealed partial class RzdiyHex104Rune : RzdiyHexBatchRune
{
	// 原版运行期追加的关键词不进入 SerializableCard，也没有公共的持久化入口。
	// 仿 HextechRunes 的 KeywordPersistenceTracker：用 CardModel 存档 Props 里的整数标记把"拾起时选中的牌"
	// 持久化，并同步克隆/升级路径，使读档、战斗副本与升级后都保留虚无。
	private const string EtherealMarkerName = "SavedRzdiy104Ethereal";
	private static readonly ConditionalWeakTable<CardModel, object> TrackedCards = new();

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new EnergyVar(1)
	];

	protected override bool IsRoleAllowed(Player player) => IsNecrobinderPlayer(player);

	public override bool HasUponPickupEffect => true;

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return player == Owner ? amount + DynamicVars.Energy.BaseValue : amount;
	}

	public override Task AfterObtained()
	{
		List<CardModel> allCards = Owner.Deck.Cards.ToList();
		int half = allCards.Count / 2;
		if (half <= 0)
		{
			return Task.CompletedTask;
		}

		List<CardModel> candidates = allCards
			.Where(static card => !card.Keywords.Contains(CardKeyword.Ethereal))
			.ToList();
		List<CardModel> picked = HextechStableRandom.PickDistinct(
			candidates,
			Math.Min(half, candidates.Count),
			(RunState)Owner.RunState,
			HextechStableRandom.CardKey,
			"rdiy-104-ethereal",
			HextechStableRandom.PlayerKey(Owner));
		foreach (CardModel card in picked)
		{
			Track(card);
			CardCmd.ApplyKeyword(card, CardKeyword.Ethereal);
		}

		if (picked.Count > 0)
		{
			Flash();
		}

		return Task.CompletedTask;
	}

	public override Task AfterCardEnteredCombat(CardModel card)
	{
		if (card.Owner == Owner
			&& IsTracked(card.DeckVersion)
			&& !card.Keywords.Contains(CardKeyword.Ethereal))
		{
			Track(card);
			card.AddKeyword(CardKeyword.Ethereal);
		}

		return Task.CompletedTask;
	}

	private static void Track(CardModel card)
	{
		TrackedCards.GetValue(card, static _ => new object());
	}

	private static bool IsTracked(CardModel? card)
	{
		return card != null && TrackedCards.TryGetValue(card, out _);
	}

	private static void WriteMarker(SerializableCard save)
	{
		save.Props ??= new SavedProperties();
		save.Props.ints ??= new List<SavedProperties.SavedProperty<int>>();
		if (save.Props.ints.Any(static property => property.name == EtherealMarkerName))
		{
			return;
		}

		save.Props.ints.Add(new SavedProperties.SavedProperty<int>(EtherealMarkerName, 1));
	}

	private static bool HasMarker(SerializableCard save)
	{
		return save.Props?.ints?.Any(static property => property.name == EtherealMarkerName && property.value != 0) == true;
	}

	[HarmonyPatch(typeof(CardModel), nameof(CardModel.ToSerializable), new Type[0])]
	[HextechPatch("rune.rdiy-104.ethereal-save", "空无之魂：虚无关键词持久化", Rune = typeof(RzdiyHex104Rune))]
	private static class SaveEtherealMarkerPatch
	{
		[HarmonyPostfix]
		private static void Postfix(CardModel __instance, SerializableCard __result)
		{
			if (IsTracked(__instance))
			{
				WriteMarker(__result);
			}
		}
	}

	[HarmonyPatch(typeof(CardModel), nameof(CardModel.FromSerializable), new[] { typeof(SerializableCard) })]
	[HextechPatch("rune.rdiy-104.ethereal-load", "空无之魂：虚无关键词持久化", Rune = typeof(RzdiyHex104Rune))]
	private static class LoadEtherealMarkerPatch
	{
		[HarmonyPostfix]
		private static void Postfix(SerializableCard save, CardModel __result)
		{
			if (!HasMarker(save))
			{
				return;
			}

			Track(__result);
			if (!__result.Keywords.Contains(CardKeyword.Ethereal))
			{
				__result.AddKeyword(CardKeyword.Ethereal);
			}
		}
	}

	[HarmonyPatch(typeof(RunState), nameof(RunState.CloneCard), typeof(CardModel))]
	[HextechPatch("rune.rdiy-104.ethereal-clone-deck", "空无之魂：虚无关键词持久化", Rune = typeof(RzdiyHex104Rune))]
	private static class DeckCloneEtherealPatch
	{
		[HarmonyPostfix]
		private static void Postfix(CardModel mutableCard, CardModel __result)
		{
			if (!IsTracked(mutableCard))
			{
				return;
			}

			Track(__result);
			if (!__result.Keywords.Contains(CardKeyword.Ethereal))
			{
				__result.AddKeyword(CardKeyword.Ethereal);
			}
		}
	}

	[HarmonyPatch(typeof(CombatState), nameof(CombatState.CloneCard), typeof(CardModel))]
	[HextechPatch("rune.rdiy-104.ethereal-clone-combat", "空无之魂：虚无关键词持久化", Rune = typeof(RzdiyHex104Rune))]
	private static class CombatCloneEtherealPatch
	{
		[HarmonyPostfix]
		private static void Postfix(CardModel mutableCard, CardModel __result)
		{
			if (!IsTracked(mutableCard))
			{
				return;
			}

			Track(__result);
			if (!__result.Keywords.Contains(CardKeyword.Ethereal))
			{
				__result.AddKeyword(CardKeyword.Ethereal);
			}
		}
	}

	[HarmonyPatch]
	[HextechPatch("rune.rdiy-104.ethereal-rebuild", "空无之魂：虚无关键词持久化", Rune = typeof(RzdiyHex104Rune))]
	private static class EtherealRebuildPatch
	{
		[HarmonyTargetMethods]
		private static IEnumerable<MethodBase> TargetMethods()
		{
			yield return AccessTools.Method(typeof(CardModel), "FinalizeUpgradeInternal", Type.EmptyTypes);
#if STS2_114_OR_NEWER
			yield return AccessTools.Method(typeof(CardModel), "DowngradeInternal", [typeof(int)]);
#else
			yield return AccessTools.Method(typeof(CardModel), "DowngradeInternal", Type.EmptyTypes);
#endif
		}

		[HarmonyPrefix]
		private static void Prefix(CardModel __instance, out bool __state)
		{
			__state = IsTracked(__instance);
		}

		[HarmonyPostfix]
		private static void Postfix(CardModel __instance, bool __state)
		{
			if (!__state)
			{
				return;
			}

			Track(__instance);
			if (!__instance.Keywords.Contains(CardKeyword.Ethereal))
			{
				__instance.AddKeyword(CardKeyword.Ethereal);
			}
		}
	}
}
/// <summary>选择任意张攻击牌，其变化为小刀</summary>
public sealed partial class RzdiyHex105Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Shiv>()
	];
	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		List<CardModel> attacks = Owner.Deck.Cards
			.Where(static card => card.Type == CardType.Attack && card.IsTransformable)
			.ToList();
		if (attacks.Count == 0)
		{
			return;
		}

		IEnumerable<CardModel> selected = await CardSelectCmd.FromDeckGeneric(
			Owner,
			new CardSelectorPrefs(CardSelectorPrefs.TransformSelectionPrompt, 0, attacks.Count)
			{
				Cancelable = true,
				RequireManualConfirmation = true
			},
			static card => card.Type == CardType.Attack && card.IsTransformable);
		List<CardTransformation> transformations = selected
			.Select(card => new CardTransformation(card, Owner.RunState.CreateCard<Shiv>(Owner)))
			.ToList();
		if (transformations.Count == 0)
		{
			return;
		}

		Flash();
		await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout);
	}
}

/// <summary>当你用小刀攻击到带虚弱的敌人，生成一张小刀，每回合最多触发两次</summary>
public sealed partial class RzdiyHex106Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Shiv>()
	];
	private int _triggersThisTurn;

	protected override bool IsRoleAllowed(Player player) => IsSilentPlayer(player);

	public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
	{
		if (Owner.Creature.IsDead
			|| target.Side != CombatSide.Enemy
			|| target.IsDead
			|| result.TotalDamage <= 0
			|| cardSource is not Shiv
			|| !IsDamageFromOwner(dealer, cardSource)
			|| target.GetPowerAmount<WeakPower>() <= 0)
		{
			return;
		}

		if (Owner.Creature.CombatState is not { } combatState)
		{
			return;
		}

		EnsureTurnScopedStateCurrent(() => _triggersThisTurn = 0);
		if (!TryConsumeTurnProc(ref _triggersThisTurn, 2))
		{
			return;
		}

		Flash([target]);
		await Shiv.CreateInHand(Owner, combatState, Owner);
	}
}

/// <summary>每回合当你首次造成未被格挡的伤害时，对目标打出一张狂宴</summary>
public sealed partial class RzdiyHex107Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Feed>()
	];
	private bool _triggeredThisTurn;

	protected override bool IsRoleAllowed(Player player) => IsIroncladPlayer(player);

	public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
	{
		if (Owner.Creature.IsDead
			|| target.Side != CombatSide.Enemy
			|| target.IsDead
			|| result.UnblockedDamage <= 0
			|| !IsDamageFromOwner(dealer, cardSource)
			|| Owner.Creature.CombatState is not { } combatState)
		{
			return;
		}

		EnsureTurnScopedStateCurrent(() => _triggeredThisTurn = false);
		if (_triggeredThisTurn)
		{
			return;
		}

		_triggeredThisTurn = true;
		UpdateTurnScopedStateIdentity();
		Flash([target]);
		CardModel feed = combatState.CreateCard<Feed>(Owner);
		await CardCmd.AutoPlay(choiceContext, feed, target);
	}
}

/// <summary>战斗开始时，随机将一张未升级的塔罗牌置入手牌，这章牌带有保留</summary>
public sealed partial class RzdiyHex108Rune : RzdiyHexBatchRune
{
	private bool _grantedThisCombat;

	protected override bool IsRoleAllowed(Player player) => true;

	public override Task BeforeCombatStart()
	{
		_grantedThisCombat = false;
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_grantedThisCombat = false;
		return Task.CompletedTask;
	}

	public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, HextechCombatState combatState)
	{
		if (player != Owner || Owner.Creature.IsDead || _grantedThisCombat)
		{
			return;
		}

		List<CardModel> pool = TarotCards.All
			.Where(card => card.IsAllowedInRun(Owner.RunState) && !card.IsUpgraded)
			.ToList();
		if (pool.Count == 0)
		{
			return;
		}

		_grantedThisCombat = true;
		CardModel canonical = HextechStableRandom.Pick(
			pool,
			(RunState)Owner.RunState,
			HextechStableRandom.CardKey,
			"rdiy-108-tarot",
			HextechStableRandom.PlayerKey(Owner));
		CardModel card = combatState.CreateCard(canonical, Owner);
		card.AddKeyword(CardKeyword.Retain);
		Flash();
		await HextechCardGeneration.AddGeneratedCardToCombat(card, PileType.Hand, addedByPlayer: true);
	}
}

/// <summary>+2药水栏位，填充1药水 每场战斗开始时，依次触发你拥有药水50%的效果</summary>
public sealed partial class RzdiyHex109Rune : RzdiyHexBatchRune
{
	private bool _triggeredThisCombat;

	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		await PlayerCmd.GainMaxPotionCount(2, Owner);
		if (!Owner.HasOpenPotionSlots)
		{
			return;
		}

		List<PotionModel> options = HextechGameApiCompat.GetPotionOptions(Owner).ToList();
		if (options.Count == 0)
		{
			return;
		}

		PotionModel canonical = HextechStableRandom.Pick(
			options,
			(RunState)Owner.RunState,
			HextechStableRandom.PotionKey,
			"rdiy-109-fill",
			HextechStableRandom.PlayerKey(Owner));
		await PotionCmd.TryToProcure(canonical.ToMutable(), Owner);
		Flash();
	}

	public override Task BeforeCombatStart()
	{
		_triggeredThisCombat = false;
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_triggeredThisCombat = false;
		return Task.CompletedTask;
	}

	public override async Task AfterPlayerTurnStartEarly(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner
			|| Owner.Creature.IsDead
			|| _triggeredThisCombat
			|| Owner.PlayerCombatState == null
			|| Owner.PlayerCombatState.TurnNumber != 1
			|| Owner.Creature.CombatState is not { } combatState)
		{
			return;
		}

		_triggeredThisCombat = true;
		foreach (PotionModel potion in Owner.Potions.ToList())
		{
			await TryTriggerPotionAtHalfPower(choiceContext, combatState, potion);
		}
	}

	// 原版没有"不消耗药水、按 50% 数值结算一次效果"的公开入口：这里把该药水的所有 DynamicVar 数值临时减半后
	// 反射调用受保护的 OnUse，并在 finally 原样还原（伤害、格挡、治疗百分比、药水能力层数、抽牌等全部走同一张表）。
	// 没有数值可分的二元效果（如选牌/改费/复制下一张）按整次效果触发；异常只记录并跳过，不影响其余药水。
	private async Task TryTriggerPotionAtHalfPower(PlayerChoiceContext choiceContext, HextechCombatState combatState, PotionModel potion)
	{
		if (potion.Usage is PotionUsage.Automatic or PotionUsage.None)
		{
			return;
		}

		Creature? target = ChoosePotionTarget(potion, combatState);
		if (potion.TargetType.IsSingleTarget() && target == null)
		{
			return;
		}

		MethodInfo? onUse = potion.GetType().GetMethod("OnUse", BindingFlags.Instance | BindingFlags.NonPublic);
		if (onUse == null)
		{
			return;
		}

		List<(DynamicVar Var, decimal Value)> originals = [];
		try
		{
			foreach (DynamicVar dynamicVar in potion.DynamicVars.Values)
			{
				originals.Add((dynamicVar, dynamicVar.BaseValue));
				dynamicVar.BaseValue = Math.Floor(dynamicVar.BaseValue * 0.5m);
			}

			if (onUse.Invoke(potion, [choiceContext, target]) is Task task)
			{
				await task;
			}

			Flash();
		}
		catch (Exception ex)
		{
			HextechLog.Warn("Rzdiy109", $"Potion half-effect skipped for {potion.Id.Entry}: {ex.GetType().Name}: {ex.Message}");
		}
		finally
		{
			foreach ((DynamicVar dynamicVar, decimal value) in originals)
			{
				dynamicVar.BaseValue = value;
			}
		}
	}

	private Creature? ChoosePotionTarget(PotionModel potion, HextechCombatState combatState)
	{
		return potion.TargetType switch
		{
			TargetType.Self => Owner.Creature,
			TargetType.AnyPlayer => Owner.Creature,
			TargetType.AnyEnemy => combatState.HittableEnemies.FirstOrDefault(static c => c.IsAlive),
			TargetType.AnyAlly => combatState.Players
				.Select(static p => p.Creature)
				.FirstOrDefault(c => c != Owner.Creature && c.IsAlive),
			_ => null
		};
	}
}

/// <summary>回合结束时，如果没有格挡，则获得10点格挡</summary>
public sealed partial class RzdiyHex110Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task BeforeTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side != Owner.Creature.Side || Owner.Creature.IsDead || Owner.Creature.Block > 0)
		{
			return;
		}

		Flash([Owner.Creature]);
		await CreatureCmd.GainBlock(Owner.Creature, 10m, ValueProp.Unpowered, null);
	}
}

/// <summary>回合开始时获得一层脆弱，回合结束时获得16格档</summary>
public sealed partial class RzdiyHex111Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner || Owner.Creature.IsDead)
		{
			return;
		}

		Flash([Owner.Creature]);
		await PowerCmd.Apply<FrailPower>(choiceContext, Owner.Creature, 1m, null, null);
	}

	public override async Task BeforeTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side != Owner.Creature.Side || Owner.Creature.IsDead)
		{
			return;
		}

		await CreatureCmd.GainBlock(Owner.Creature, 16m, ValueProp.Unpowered, null);
	}
}

/// <summary>拾起时，获得一瓶药水，获得50金币，将你的最大生命提升五，获得一张牌，随机升级一张牌</summary>
public sealed partial class RzdiyHex112Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	// 2026-12-22 round119 新 E：获得一瓶药水、50金币、最大生命+5、获得一张牌、随机升级一张牌。
	// 「获得药水和卡牌参考原版遗物失物盒」→ 同 LostCoffer 的 RewardsCmd.OfferCustom：
	//   CardReward(角色卡池/Other/RegularEncounter, 3 选 1) + PotionReward。
	// 药水仍按 round44 的稳定加权选出（10/25/65，同分布），再用 PotionReward 展示，保多人一致。
	public override async Task AfterObtained()
	{
		await PlayerCmd.GainGold(50, Owner);
		await CreatureCmd.GainMaxHp(Owner.Creature, 5m);

		List<Reward> rewards = [];
		CardCreationOptions cardOptions = new(
			[Owner.Character.CardPool],
			CardCreationSource.Other,
			CardRarityOddsType.RegularEncounter);
		rewards.Add(new CardReward(cardOptions, 3, Owner));
		PotionModel? potion = PickStableOutOfCombatPotion(Owner);
		if (potion != null)
		{
			rewards.Add(new PotionReward(potion.ToMutable(), Owner));
		}

		await RewardsCmd.OfferCustom(Owner, rewards);

		// 领完牌后（新选的牌也已入牌组）再随机升级一张可升级牌。
		List<CardModel> upgradable = Owner.Deck.Cards.Where(static card => card.IsUpgradable).ToList();
		if (upgradable.Count > 0)
		{
			CardModel chosen = HextechStableRandom.Pick(
				upgradable,
				(RunState)Owner.RunState,
				HextechStableRandom.CardKey,
				"rdiy-112-upgrade",
				HextechStableRandom.PlayerKey(Owner));
			CardCmd.Upgrade(chosen);
		}

		Flash();
	}

	// 多人同步：原版 CreateRandomPotionsOutOfCombat(Owner.PlayerRng.NonCombatGeneration) 会读取玩家本地 RNG。
	// 改为 HextechStableRandom 的同分布随机（10% rare / 25% uncommon / 65% common），同状态同结果。
	private static PotionModel? PickStableOutOfCombatPotion(Player owner)
	{
		RunState runState = (RunState)owner.RunState;
		List<PotionModel> pool = PotionFactory.GetPotionOptions(owner).ToList();
		if (pool.Count == 0)
		{
			return null;
		}

		int rarityRoll = HextechStableRandom.Index(runState, 100, "rdiy-112-potion-rarity", HextechStableRandom.PlayerKey(owner));
		PotionRarity rarity = rarityRoll < 10 ? PotionRarity.Rare : rarityRoll < 35 ? PotionRarity.Uncommon : PotionRarity.Common;
		List<PotionModel> candidates = pool.Where(p => p.Rarity == rarity).ToList();
		if (candidates.Count == 0)
		{
			candidates = pool;
		}

		return HextechStableRandom.Pick(candidates, runState, HextechStableRandom.PotionKey, "rdiy-112-potion", HextechStableRandom.PlayerKey(owner));
	}

}


/// <summary>在每回合开始时获得能量，你无法在休息处锻造升级卡牌</summary>
public sealed partial class RzdiyHex113Rune : RzdiyHexBatchRune
{
	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new EnergyVar(1)
	];

	protected override bool IsRoleAllowed(Player player) => true;

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return player == Owner ? amount + DynamicVars.Energy.BaseValue : amount;
	}

	public override bool TryModifyRestSiteOptions(Player player, ICollection<RestSiteOption> options)
	{
		if (player != Owner)
		{
			return false;
		}

		int removed = 0;
		foreach (RestSiteOption option in options.Where(static o => o.OptionId == "SMITH").ToList())
		{
			if (options.Remove(option))
			{
				removed++;
			}
		}

		return removed > 0;
	}
}

/// <summary>在每回合开始时获得能量，你无法在休息处休息</summary>
public sealed partial class RzdiyHex114Rune : RzdiyHexBatchRune
{
	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new EnergyVar(1)
	];

	protected override bool IsRoleAllowed(Player player) => true;

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return player == Owner ? amount + DynamicVars.Energy.BaseValue : amount;
	}

	public override bool TryModifyRestSiteOptions(Player player, ICollection<RestSiteOption> options)
	{
		if (player != Owner)
		{
			return false;
		}

		int removed = 0;
		foreach (RestSiteOption option in options.Where(static o => o.OptionId == "HEAL").ToList())
		{
			if (options.Remove(option))
			{
				removed++;
			}
		}

		return removed > 0;
	}
}

// 113 融之锤移除 SMITH、114 咖啡杯移除 HEAL；两者同时拥有时 BeginRestSite 后 options.Count==0。
// 原版 completionTaskSource 只在「选完一个选项使列表归零」时 SetResult；0 初始选项永远不完成，
// RestSiteRoom.Exit 的 await AfterAllRestSitesCompleted() 就永远等下去 → 火堆卡死。
// 这里给 BeginRestSite 加 postfix：任何玩家初始 0 选项立即完成其 completionTaskSource；
// 再用 NRestSiteRoom._Ready postfix 调 ShowProceedButton（Options==0 时），保证可正常离开火堆。
[HarmonyPatch(typeof(RestSiteSynchronizer), nameof(RestSiteSynchronizer.BeginRestSite))]
internal static class RzdiyHex113114RestSiteCompletionPatch
{
	[HarmonyPostfix]
	private static void Postfix(RestSiteSynchronizer __instance)
	{
		try
		{
			FieldInfo? restSitesField = typeof(RestSiteSynchronizer).GetField("_restSites", BindingFlags.Instance | BindingFlags.NonPublic);
			if (restSitesField?.GetValue(__instance) is not System.Collections.IEnumerable restSites)
			{
				return;
			}

			foreach (object restSite in restSites)
			{
				Type siteType = restSite.GetType();
				FieldInfo? optionsField = siteType.GetField("options", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				if (optionsField?.GetValue(restSite) is not System.Collections.ICollection options || options.Count != 0)
				{
					continue;
				}

				FieldInfo? completionField = siteType.GetField("completionTaskSource", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				object? completion = completionField?.GetValue(restSite);
				MethodInfo? trySetResult = completion?.GetType().GetMethod("TrySetResult", BindingFlags.Instance | BindingFlags.Public, null, Type.EmptyTypes, null);
				if (trySetResult != null)
				{
					trySetResult.Invoke(completion, null);
					HextechLog.Info("Rzdiy113114", "Rest site started with 0 options (融合之锤+咖啡杯); completed completionTaskSource so exiting will not hang.");
				}
			}
		}
		catch (Exception ex)
		{
			HextechLog.Warn("Rzdiy113114", $"Rest site zero-option completion patch failed: {ex.GetType().Name}: {ex.Message}");
		}
	}
}

[HarmonyPatch(typeof(NRestSiteRoom), nameof(NRestSiteRoom._Ready))]
internal static class RzdiyHex113114RestSiteProceedPatch
{
	[HarmonyPostfix]
	private static void Postfix(NRestSiteRoom __instance)
	{
		try
		{
			if (__instance.Options.Count == 0)
			{
				MethodInfo? showProceed = typeof(NRestSiteRoom).GetMethod("ShowProceedButton", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				showProceed?.Invoke(__instance, null);
			}
		}
		catch (Exception ex)
		{
			HextechLog.Warn("Rzdiy113114", $"Rest site zero-option proceed patch failed: {ex.GetType().Name}: {ex.Message}");
		}
	}
}

/// <summary>每章额外增加一个特殊的商店节点，里面只会售卖商店遗物</summary>
public sealed partial class RzdiyHex115Rune : RzdiyHexBatchRune
{
	// 特殊商店的坐标（Quest 标记不进 SerializableMapPoint，读档后要按坐标把它加回地图节点）。
	private int _savedShopAct = -1;
	private int _savedShopCol = -1;
	private int _savedShopRow = -1;

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedShopAct
	{
		get => _savedShopAct;
		set => _savedShopAct = value;
	}

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedShopCol
	{
		get => _savedShopCol;
		set => _savedShopCol = value;
	}

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedShopRow
	{
		get => _savedShopRow;
		set => _savedShopRow = value;
	}

	protected override bool IsRoleAllowed(Player player) => true;

	// 会员卡可能在任意本幕获取（选海克斯奖励、事件、GM 等）。原来只在“仍处出生点”时同 seed 重生地图，
	// 中后期拿到 115 时地图早已生成完，特殊商店永远不会出现。现在获取后直接把当前地图包一层、Boss 前追加节点，
	// 再通知地图界面重建（InvokeMapChanged）。出生点的旧重生成路径仍保留：若拿到时地图尚不可用，MapRefresh 仍会兜底。
	public override async Task AfterObtained()
	{
		try
		{
			if (Owner?.RunState is not RunState runState
				|| runState.Map is RzdiyExtraShopActMap
				|| runState.Map is not (StandardActMap or HextechNodeActMap or SpoilsActMap or SavedActMap))
			{
				return;
			}

			if (TryAppendSpecialShopToCurrentMap(runState, runState.CurrentActIndex))
			{
				AbstractRoom? preFinished = runState.CurrentRoom is EventRoom { IsPreFinished: true } ? runState.CurrentRoom : null;
				await SaveManager.Instance.SaveRun(preFinished, saveProgress: false);
			}
		}
		catch (Exception ex)
		{
			HextechLog.Warn("Rzdiy115", $"AfterObtained map append failed: {ex.GetType().Name}: {ex.Message}");
		}
	}

	// 把当前 ActMap（已含已访问节点/已改的类型）复制为 RzdiyExtraShopActMap，再在 Boss 前插入特殊商店节点。
	// 只改当前 runState 的内存地图；调用方负责存档/重绘（InvokeMapChanged）。
	private static bool TryAppendSpecialShopToCurrentMap(RunState runState, int actIndex)
	{
		if (runState.Map is RzdiyExtraShopActMap)
		{
			return false;
		}

		if (runState.Map is not (StandardActMap or HextechNodeActMap or SpoilsActMap or SavedActMap))
		{
			return false;
		}

		RzdiyHex115Rune? marker = null;
		foreach (Player player in runState.Players)
		{
			marker = player.GetRelic<RzdiyHex115Rune>();
			if (marker != null)
			{
				break;
			}
		}

		if (marker == null || runState.Map.GetAllMapPoints().Any(static p => p.Quests.Any(static q => q is RzdiyHex115Rune)))
		{
			return false;
		}

		RzdiyExtraShopActMap wrapper = new(runState.Map);
		if (!wrapper.AppendShopBeforeBoss(marker) || wrapper.CreatedShopPoint is not { } shopPoint)
		{
			return false;
		}

		runState.Map = wrapper;
		foreach (Player player in runState.Players)
		{
			RzdiyHex115Rune? rune = player.GetRelic<RzdiyHex115Rune>();
			if (rune == null)
			{
				continue;
			}

			rune.SavedShopAct = actIndex;
			rune.SavedShopCol = shopPoint.coord.col;
			rune.SavedShopRow = shopPoint.coord.row;
		}

		RunManager.Instance.InvokeMapChanged(clearDrawings: false);
		HextechLog.Info("Rzdiy115", $"Added special shop node to current map in act {actIndex} (AfterObtained).");
		return true;
	}

	public override ActMap ModifyGeneratedMapLate(IRunState runState, ActMap map, int actIndex)
	{
		if (map is RzdiyExtraShopActMap)
		{
			return map;
		}

		if (map is not (StandardActMap or HextechNodeActMap or SpoilsActMap or SavedActMap))
		{
			return map;
		}

		if (runState.Players.All(static p => p.GetRelic<RzdiyHex115Rune>() == null))
		{
			return map;
		}

		// 2026-12-22 round123：读档时 map 是 SavedActMap（不是 RzdiyExtraShopActMap），
		// 其中已包含上一份存档里 AppendShopBeforeBoss 追加的特殊商店。旧代码只靠类型识别会把它当普通图，
		// 再 Append 一个 → 读档一次多一个特殊商店节点/行，且旧节点失去 Quest。
		// 先按存档里保存的本幕坐标认回已有特殊商店：仅补星空 Quest，不再追加。
		if (TryReuseSavedSpecialShop(runState, map, actIndex))
		{
			return map;
		}

		RzdiyExtraShopActMap wrapper = new(map);
		if (!wrapper.AppendShopBeforeBoss(this))
		{
			return map;
		}

		if (wrapper.CreatedShopPoint is { } shopPoint)
		{
			RecordShopPoint(runState, actIndex, shopPoint);
		}

		HextechLog.Info("Rzdiy115", $"Added special shop node to act {actIndex}.");
		return wrapper;
	}

	// 把本幕特殊商店坐标写回所有 115 持有者（原来只写触发 ModifyGeneratedMapLate 的第一个 holder，
	// 其余人的 SavedShopAct 会一直停在旧幕，读档后 AfterMapGenerated 无法恢复其 Quest 星标）。
	private static void RecordShopPoint(IRunState runState, int actIndex, MapPoint shopPoint)
	{
		foreach (Player player in runState.Players)
		{
			RzdiyHex115Rune? rune = player.GetRelic<RzdiyHex115Rune>();
			if (rune == null)
			{
				continue;
			}

			rune.SavedShopAct = actIndex;
			rune.SavedShopCol = shopPoint.coord.col;
			rune.SavedShopRow = shopPoint.coord.row;
		}
	}

	// SavedActMap 读档恢复（Quests 不序列化）：若任一 holder 存档坐标在最终 map 上是 Shop，
	// 认它为本幕特殊商店并只补 Quest / 归一化所有 holder 的 SavedShop 坐标，不再重复 Append。
	private static bool TryReuseSavedSpecialShop(IRunState runState, ActMap map, int actIndex)
	{
		foreach (Player player in runState.Players)
		{
			RzdiyHex115Rune? rune = player.GetRelic<RzdiyHex115Rune>();
			if (rune == null
				|| rune.SavedShopAct != actIndex
				|| rune.SavedShopCol < 0
				|| rune.SavedShopRow < 0)
			{
				continue;
			}

			MapPoint? point = map.GetPoint(rune.SavedShopCol, rune.SavedShopRow);
			if (point == null || point.PointType != MapPointType.Shop)
			{
				continue;
			}

			foreach (Player other in runState.Players)
			{
				RzdiyHex115Rune? otherRune = other.GetRelic<RzdiyHex115Rune>();
				if (otherRune != null)
				{
					otherRune.SavedShopAct = actIndex;
					otherRune.SavedShopCol = rune.SavedShopCol;
					otherRune.SavedShopRow = rune.SavedShopRow;
				}
			}

			if (!point.Quests.Any(static q => q is RzdiyHex115Rune))
			{
				point.AddQuest(rune);
			}

			HextechLog.Info("Rzdiy115", $"Reused saved special shop at ({rune.SavedShopCol},{rune.SavedShopRow}) in act {actIndex}; skipped duplicate append.");
			return true;
		}

		return false;
	}

	// 读档/重进后 Quests 不会从 SerializableMapPoint 反序列化；按存档里的坐标把 Quest 星标重新挂上。
	// round123：只认本幕 SavedShopAct 指向的 Shop 节点，并清掉地图上其它 RzdiyHex115Rune 旧标签
	// （跨层残留/抄来的 Quest），不碰其它符文的 Quest（尤其 SpoilsMap 藏宝图标记）。
	public override Task AfterMapGenerated(ActMap map, int actIndex)
	{
		MapPoint? point = null;
		if (actIndex == _savedShopAct && _savedShopCol >= 0 && _savedShopRow >= 0)
		{
			point = map.GetPoint(_savedShopCol, _savedShopRow);
			if (point != null && point.PointType != MapPointType.Shop) point = null;
		}

		foreach (MapPoint p in map.GetAllMapPoints())
		{
			if (ReferenceEquals(p, point)) continue;
			foreach (RzdiyHex115Rune stale in p.Quests.OfType<RzdiyHex115Rune>().ToList())
			{
				p.RemoveQuest(stale);
			}
		}

		if (point != null && !point.Quests.Contains(this))
		{
			point.AddQuest(this);
		}

		return Task.CompletedTask;
	}

	// 地图上的"特殊商店"用本符文的 Quest 星标标记；进店时只保留商店稀有度遗物。
	// MerchantInventory 在 MerchantRoom.EnterInternal 的 OnMerchantEntered 时就已按原版建好并随即建 UI，
	// 没有可在其之前介入的模型钩子，故对 OnMerchantEntered 加针对性的 Postfix。
	// 卖完后的补货由 SpecialShopRelicRarityPatch 在 FillSlot 入口强制为 Shop 稀有度，整间店从头到尾只出商店遗物。
	[HarmonyPatch(typeof(MerchantSynchronizer), nameof(MerchantSynchronizer.OnMerchantEntered))]
	[HextechPatch("rune.rdiy-115.shop-inventory", "会员卡：特殊商店只售商店遗物", Rune = typeof(RzdiyHex115Rune))]
	private static class ExtraShopInventoryPatch
	{
		[HarmonyPostfix]
		private static void Postfix()
		{
			try
			{
				RunState? runState = RunManager.Instance.DebugOnlyGetState();
				if (runState == null || !IsSpecialShopActive())
				{
					return;
				}

				foreach (Player player in runState.Players)
				{
					if (player.GetRelic<RzdiyHex115Rune>() == null)
					{
						continue;
					}

					MerchantInventory inventory = RunManager.Instance.MerchantSynchronizer.GetInventoryFor(player);
					FilterSpecialShopInventory(inventory);
				}
			}
			catch (Exception ex)
			{
				HextechLog.Warn("Rzdiy115", $"Special shop filtering failed: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}

	internal static bool IsSpecialShopActive()
	{
		RunState? runState = RunManager.Instance.DebugOnlyGetState();
		if (runState == null || runState.CurrentMapCoord is not { } coord)
		{
			return false;
		}

		if (!runState.Players.Any(static player => player.GetRelic<RzdiyHex115Rune>() != null))
		{
			return false;
		}

		MapPoint? point = runState.Map.GetPoint(coord);
		if (point != null && point.Quests.Any(static quest => quest is RzdiyHex115Rune))
		{
			return true;
		}

		// 读档/重生成后 Quests 可能丢失：再用保存的本幕特殊商店坐标兜底。
		foreach (Player player in runState.Players)
		{
			RzdiyHex115Rune? rune = player.GetRelic<RzdiyHex115Rune>();
			if (rune != null
				&& rune.SavedShopAct == runState.CurrentActIndex
				&& rune.SavedShopCol == coord.col
				&& rune.SavedShopRow == coord.row)
			{
				return true;
			}
		}
		return false;
	}

	// 115 的 FilterSpecialShopInventory 可能把货架删到不足 3 件（例如 063 混池中的先古位被滤掉），
	// 但 NMerchantInventory 的 3 个 Relic 子节点仍 Visible 且 Entry=null → UpdateNavigation 访问 Entry 抛
	// NullReferenceException，商店房间 _Ready 失败=卡死。这里把空缺货位用 Shop 稀有度补回 3 格。
	private const int SpecialShopRelicSlots = 3;

	private static void EnsureSpecialShopRelicSlots(MerchantInventory inventory)
	{
		if (inventory.RelicEntries is not List<MerchantRelicEntry> relicEntries)
		{
			return;
		}

		// 必须补 Model.Rarity==Shop 的货，否则 OnMerchantEntered 的第二次 Filter 会再删掉它，回到 <3 卡死。
		for (int guard = 0; relicEntries.Count < SpecialShopRelicSlots && guard < 8; guard++)
		{
			Player player = inventory.Player;
			MerchantRelicEntry replacement = new(RelicRarity.Shop, player);
			if (replacement.Model is { Rarity: RelicRarity.Shop })
			{
				relicEntries.Add(replacement);
				continue;
			}

			// GrabBag 的 Shop 池耗尽时会回退 Circlet(None)：直接从未耗尽的 ModelDb 商店稀有度表里补，
			// 优先未在货架上的；全部用完则允许重复（至少保证 UI 3 个 Relic 子节点有 Entry，不 NRE）。
			HashSet<string> usedIds = relicEntries
				.Select(static entry => entry.Model?.Id.Entry ?? string.Empty)
				.ToHashSet(StringComparer.Ordinal);
			List<RelicModel> shopPool = ModelDb.AllRelics
				.Where(static relic => relic.Rarity == RelicRarity.Shop && relic.IsAllowedInShops)
				.OrderBy(static relic => relic.Id.Entry, StringComparer.Ordinal)
				.ToList();
			RelicModel? chosen = shopPool.FirstOrDefault(relic => !usedIds.Contains(relic.Id.Entry)) ?? shopPool.FirstOrDefault();
			if (chosen == null)
			{
				break;
			}
			relicEntries.Add(new MerchantRelicEntry(chosen.ToMutable(), player));
		}
	}

	// 在 MerchantInventory.Setup 之前再过滤一次：CreateForNormalMerchant -> Setup 期间原版在 OnMerchantEntered 内部执行，
	// 若其 Postfix 因时序/其它模组后处理漏掉，这里仍能保证进 UI 前清掉卡牌/药水/非商店附魔遗物。
	[HarmonyPatch(typeof(MerchantInventory), nameof(MerchantInventory.Setup))]
	[HextechPatch("rune.rdiy-115.shop-inventory-setup", "会员卡：特殊商店只售商店遗物", Rune = typeof(RzdiyHex115Rune))]
	private static class SpecialShopInventorySetupPatch
	{
		[HarmonyPrefix]
		private static void Prefix(MerchantInventory __instance)
		{
			try
			{
				if (__instance.Player.GetRelic<RzdiyHex115Rune>() == null || !IsSpecialShopActive())
				{
					return;
				}

				FilterSpecialShopInventory(__instance);
				int filteredRelics = __instance.RelicEntries.Count;
				EnsureSpecialShopRelicSlots(__instance);
				HextechLog.Info("Rzdiy115", $"Special shop filtered at inventory setup: relics={filteredRelics}->{__instance.RelicEntries.Count}, cards={__instance.CharacterCardEntries.Count + __instance.ColorlessCardEntries.Count}, potions={__instance.PotionEntries.Count}.");
			}
			catch (Exception ex)
			{
				HextechLog.Warn("Rzdiy115", $"Special shop setup filter failed: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}

	// 2026-12-21：会员卡(115)的两条同场触发修复。
	// 115 的 FilterSpecialShopInventory 会把卡牌/药水/删牌服务清空（特殊商店只留商店遗物），但 NMerchantInventory.Initialize
	// 只把“容器本身”SetVisible(false)，空容器里的 5 个卡槽/2 个无色槽/3 个药水槽仍是 Visible 且从未 FillSlot → Entry == null。
	// 原版 UpdateNavigation 的 GetWrappedStockedSlotInRow/GetClosestStockedSlot 会访问这些 Entry → NullReferenceException，
	// 使 NMerchantRoom._Ready 抛异常、房间永远进不去（玩家看到“死机”）。另外 _cardRemovalNode 被置 null 后仍被无条件列入导航。
	// 在 UpdateNavigation 前清理 Entry==null 的空槽节点并摘掉空删牌节点，只保留真正填充的遗物槽；所有改动只在特殊商店生效。
	// 会员卡本身就会触发；极速追杀只是把地图多两层精英后走到同一个特殊商店，不是根因。
	[HarmonyPatch(typeof(NMerchantInventory), "UpdateNavigation")]
	[HextechPatch("rune.rdiy-115.shop-navigation", "会员卡：特殊商店只售商店遗物", Rune = typeof(RzdiyHex115Rune))]
	private static class SpecialShopNavigationSanitizePatch
	{
		private static readonly BindingFlags InstancePrivate = BindingFlags.Instance | BindingFlags.NonPublic;
		private static readonly string[] SlotContainerFields =
		[
			"_characterCardContainer", "_colorlessCardContainer", "_relicContainer", "_potionContainer", "_blitzContainer"
		];

		[HarmonyPrefix]
		private static void Prefix(NMerchantInventory __instance)
		{
			try
			{
				if (!IsSpecialShopActive() || __instance.Inventory == null)
				{
					return;
				}

				int removed = 0;
				foreach (string fieldName in SlotContainerFields)
				{
					FieldInfo? field = typeof(NMerchantInventory).GetField(fieldName, InstancePrivate);
					if (field?.GetValue(__instance) is not Control container)
					{
						continue;
					}

					List<Node> emptySlots = [];
					foreach (Node child in container.GetChildren())
					{
						if (child is NMerchantSlot slot && slot.Entry == null)
						{
							emptySlots.Add(child);
						}
					}

					foreach (Node child in emptySlots)
					{
						container.RemoveChild(child);
						child.QueueFree();
						removed++;
					}
				}

				FieldInfo? removalField = typeof(NMerchantInventory).GetField("_cardRemovalNode", InstancePrivate);
				if (removalField?.GetValue(__instance) is NMerchantCardRemoval removal && removal.Entry == null)
				{
					removal.Visible = false;
					removalField.SetValue(__instance, null);
					removed++;
				}

				if (removed > 0)
				{
					HextechLog.Info("Rzdiy115", $"Pruned {removed} empty shop slot(s) before navigation (null Entry/NMerchantSlot).");
				}
			}
			catch (Exception ex)
			{
				HextechLog.Warn("Rzdiy115", $"Special shop navigation sanitize failed: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}

	// 买走商店遗物后 MerchantRelicEntry.RestockAfterPurchase 会按随机稀有度补货；
	// 在 FillSlot 入口把"特殊商店"内的补货稀有度钉死为 Shop，保证从头到尾只卖商店遗物。
	[HarmonyPatch(typeof(MerchantRelicEntry), "FillSlot", new[] { typeof(RelicRarity), typeof(IEnumerable<RelicModel>) })]
	[HextechPatch("rune.rdiy-115.shop-relic-restock", "会员卡：特殊商店只售商店遗物", Rune = typeof(RzdiyHex115Rune))]
	private static class SpecialShopRelicRarityPatch
	{
		[HarmonyPrefix]
		private static void Prefix(ref RelicRarity rarity)
		{
			try
			{
				if (rarity != RelicRarity.Shop && IsSpecialShopActive())
				{
					rarity = RelicRarity.Shop;
				}
			}
			catch (Exception ex)
			{
				HextechLog.Warn("Rzdiy115", $"Special shop rarity guard failed: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}

	// 海克斯选择发生在本幕地图生成之后：选到本符文时若还在出生点，按既有的地图符文做法同种重生成当前幕地图，
	// 让 ModifyGeneratedMapLate 有机会把特殊商店节点加进本地图。
	[HarmonyPatch]
	[HextechPatch("rune.rdiy-115.map-refresh", "会员卡：选到后刷新本地图", Rune = typeof(RzdiyHex115Rune))]
	private static class MapRefreshAfterSelectionPatch
	{
		[HarmonyTargetMethod]
		private static MethodBase? TargetMethod()
		{
			Type? coordinator = typeof(HextechRelicBase).Assembly.GetType("HextechRunes.HextechRuneSelectionCoordinator");
			return coordinator?
				.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
				.FirstOrDefault(static method => method.Name == "CompleteStageAsync" && method.GetParameters().Length == 4);
		}

		[HarmonyPostfix]
		// 0.11.0：CompleteStageAsync 第一参改为 StageSelectionSession，用 __0/__2 按位置接参并反射其 Run。
		private static void Postfix(object? __0, int __2, ref Task __result)
		{
			RunState? runState = PackMapRuneRefreshPatch.GetSessionRun(__0);
			if (runState == null)
			{
				return;
			}

			__result = AfterSelectionAsync(__result, runState, __2);
		}

		private static async Task AfterSelectionAsync(Task original, RunState runState, int actIndex)
		{
			await original;
			try
			{
				if (runState.CurrentActIndex != actIndex
					|| runState.Players.All(static p => p.GetRelic<RzdiyHex115Rune>() == null)
					|| runState.Map is RzdiyExtraShopActMap
					|| runState.Map is not (StandardActMap or HextechNodeActMap or SpoilsActMap or SavedActMap)
					|| runState.VisitedMapCoords.Any(static c => c.row > 0)
					|| (runState.CurrentMapCoord is { } current && current.row > 0))
				{
					return;
				}

				HextechLog.Info("Rzdiy115", $"Rune selected after map generation; regenerating act {actIndex} for the extra shop node.");
				await RunManager.Instance.GenerateMap();
				AbstractRoom? preFinished = runState.CurrentRoom is EventRoom { IsPreFinished: true } ? runState.CurrentRoom : null;
				await SaveManager.Instance.SaveRun(preFinished, saveProgress: false);
			}
			catch (Exception ex)
			{
				HextechLog.Warn("Rzdiy115", $"Map refresh after selection failed: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}

	private static void FilterSpecialShopInventory(MerchantInventory inventory)
	{
		ClearList(inventory.CharacterCardEntries);
		ClearList(inventory.ColorlessCardEntries);
		ClearList(inventory.PotionEntries);
		if (inventory.RelicEntries is List<MerchantRelicEntry> relicEntries)
		{
			relicEntries.RemoveAll(static entry => entry.Model?.Rarity != RelicRarity.Shop);
		}

		if (inventory.CardRemovalEntry != null)
		{
			typeof(MerchantInventory)
				.GetProperty(nameof(MerchantInventory.CardRemovalEntry))
				?.GetSetMethod(nonPublic: true)
				?.Invoke(inventory, [null]);
		}
	}

	private static void ClearList<T>(IReadOnlyList<T> list)
	{
		if (list is List<T> mutable)
		{
			mutable.Clear();
		}
	}
}

internal sealed class RzdiyExtraShopActMap : ActMap
{
	private MapPoint?[,] _grid;
	private readonly MapPoint _boss;
	private readonly MapPoint _start;
	private readonly MapPoint? _secondBoss;
	private readonly HextechNodeActMap? _innerNodeMap;

	internal MapPoint? CreatedShopPoint { get; private set; }

	// 会员卡可能包在极速追杀/宝藏发掘的 HextechNodeActMap 外面；保留原包装器，
	// 让地图刷新 IsFullyApplied 能回查 rare/rapid/explorer 已应用状态，避免重复重启地图。
	internal bool HasAppliedFromNode(string key) => _innerNodeMap?.HasApplied(key) == true;

	internal RzdiyExtraShopActMap(ActMap inner)
	{
		_innerNodeMap = inner as HextechNodeActMap;
		int cols = inner.GetColumnCount();
		int rows = inner.GetRowCount();
		_grid = new MapPoint?[cols, rows];

		HashSet<MapPoint> gridPoints = inner.GetAllMapPoints().ToHashSet();
		List<MapPoint> allPoints = [];
		HashSet<MapPoint> seen = [];
		void Visit(MapPoint point)
		{
			if (!seen.Add(point))
			{
				return;
			}

			allPoints.Add(point);
			foreach (MapPoint child in point.Children) Visit(child);
			foreach (MapPoint parent in point.parents) Visit(parent);
		}

		foreach (MapPoint point in inner.GetAllMapPoints()) Visit(point);
		Visit(inner.StartingMapPoint);
		Visit(inner.BossMapPoint);
		if (inner.SecondBossMapPoint != null) Visit(inner.SecondBossMapPoint);
		foreach (MapPoint point in inner.startMapPoints) Visit(point);

		Dictionary<MapPoint, MapPoint> copies = new();
		foreach (MapPoint point in allPoints)
		{
			MapPoint copy = new(point.coord.col, point.coord.row)
			{
				PointType = point.PointType,
				CanBeModified = point.CanBeModified
			};
			copies[point] = copy;
			if (gridPoints.Contains(point)
				&& point.coord.col >= 0 && point.coord.col < cols
				&& point.coord.row >= 0 && point.coord.row < rows)
			{
				_grid[point.coord.col, point.coord.row] = copy;
			}
		}

		foreach (MapPoint point in allPoints)
		{
			MapPoint copy = copies[point];
			foreach (MapPoint child in point.Children)
			{
				if (copies.TryGetValue(child, out MapPoint? copiedChild))
				{
					copy.AddChildPoint(copiedChild);
				}
			}

			foreach (AbstractModel quest in point.Quests) copy.AddQuest(quest);
		}

		foreach (MapPoint point in inner.startMapPoints) startMapPoints.Add(copies[point]);
		_start = copies[inner.StartingMapPoint];
		_boss = copies[inner.BossMapPoint];
		_secondBoss = inner.SecondBossMapPoint == null ? null : copies[inner.SecondBossMapPoint];
	}

	public override MapPoint BossMapPoint => _boss;

	public override MapPoint StartingMapPoint => _start;

	public override MapPoint? SecondBossMapPoint => _secondBoss;

	protected override MapPoint?[,] Grid => _grid;

	internal bool AppendShopBeforeBoss(AbstractModel marker)
	{
		int cols = GetColumnCount();
		int oldRows = GetRowCount();
		if (oldRows <= 1)
		{
			return false;
		}

		List<MapPoint> lastRow = GetPointsInRow(oldRows - 1).OrderBy(static p => p.coord.col).ToList();
		List<MapPoint> parents = lastRow.Where(p => p.Children.Contains(_boss)).ToList();
		if (parents.Count == 0)
		{
			return false;
		}

		MapPoint?[,] newGrid = new MapPoint?[cols, oldRows + 1];
		for (int r = 0; r < oldRows; r++)
		{
			for (int c = 0; c < cols; c++) newGrid[c, r] = _grid[c, r];
		}

		MapPoint parent = parents[parents.Count / 2];
		MapPoint node = new(parent.coord.col, oldRows)
		{
			PointType = MapPointType.Shop,
			CanBeModified = false
		};
		newGrid[parent.coord.col, oldRows] = node;
		foreach (MapPoint p in parents) p.AddChildPoint(node);
		node.AddChildPoint(_boss);
		node.AddQuest(marker);
		CreatedShopPoint = node;
		_grid = newGrid;

		MapCoord bossCoord = _boss.coord;
		bossCoord.row = oldRows + 1;
		_boss.coord = bossCoord;
		// round138：双 Boss 时 SecondBoss 也下移 1 行（与 boss 的 coord 不能相撞，见 HextechMapAugmentation 的修复）。
		if (_secondBoss != null)
		{
			MapCoord secondCoord = _secondBoss.coord;
			secondCoord.row += 1;
			_secondBoss.coord = secondCoord;
		}
		return true;
	}
}

/// <summary>在每回合开始时获得能量，你不能跳过卡牌选项</summary>
public sealed partial class RzdiyHex116Rune : RzdiyHexBatchRune
{
	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new EnergyVar(1)
	];

	protected override bool IsRoleAllowed(Player player) => true;

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return player == Owner ? amount + DynamicVars.Energy.BaseValue : amount;
	}

	public override bool TryModifyCardRewardAlternatives(Player player, CardReward cardReward, List<CardRewardAlternative> alternatives)
	{
		if (player != Owner)
		{
			return false;
		}

		return alternatives.RemoveAll(static alternative =>
			string.Equals(alternative.OptionId, "Skip", StringComparison.OrdinalIgnoreCase)) > 0;
	}
}

/// <summary>在每回合开始时获得能量，你无法看清房间类型</summary>
public sealed partial class RzdiyHex117Rune : RzdiyHexBatchRune
{
	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new EnergyVar(1)
	];

	protected override bool IsRoleAllowed(Player player) => true;

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return player == Owner ? amount + DynamicVars.Energy.BaseValue : amount;
	}

	// 房间类型只体现在地图节点的贴图（NNormalMapPoint.UpdateIcon）上，没有模型钩子可改。
	// 带条件守卫的针对性 Postfix：仅在持有该符文时把所有普通地图节点图标替换为 Unknown 图标。
	[HarmonyPatch(typeof(NNormalMapPoint), "UpdateIcon")]
	[HextechPatch("rune.rdiy-117.room-type-icon", "诅咒项链：无法看清房间类型", Rune = typeof(RzdiyHex117Rune))]
	private static class RoomTypeIconPatch
	{
		[HarmonyPostfix]
		private static void Postfix(NNormalMapPoint __instance)
		{
			try
			{
				if (!IsRuneActive())
				{
					return;
				}

				TextureRect? icon = IconField?.GetValue(__instance) as TextureRect;
				TextureRect? outline = OutlineField?.GetValue(__instance) as TextureRect;
				if (icon != null)
				{
					icon.Texture = ResourceLoader.Load<Texture2D>(NNormalMapPoint.IconPath("map_unknown"), null, ResourceLoader.CacheMode.Reuse);
				}

				if (outline != null)
				{
					outline.Texture = ResourceLoader.Load<Texture2D>(NNormalMapPoint.OutlinePath("map_unknown"), null, ResourceLoader.CacheMode.Reuse);
				}
			}
			catch (Exception ex)
			{
				HextechLog.Warn("Rzdiy117", $"Room type icon hiding failed: {ex.GetType().Name}: {ex.Message}");
			}
		}

		private static readonly FieldInfo? IconField = typeof(NNormalMapPoint).GetField("_icon", BindingFlags.Instance | BindingFlags.NonPublic);
		private static readonly FieldInfo? OutlineField = typeof(NNormalMapPoint).GetField("_outline", BindingFlags.Instance | BindingFlags.NonPublic);
		[ThreadStatic] private static ulong _lastFrame;
		[ThreadStatic] private static bool _lastActive;

		// 地图界面一次刷新会对每个节点调用 UpdateIcon；同一帧只查一次本地玩家遗物。
		private static bool IsRuneActive()
		{
			ulong frame = Engine.GetProcessFrames();
			if (frame == _lastFrame) return _lastActive;
			RunState? runState = RunManager.Instance.DebugOnlyGetState();
			_lastActive = runState != null && LocalContext.GetMe(runState.Players)?.GetRelic<RzdiyHex117Rune>() != null;
			_lastFrame = frame;
			return _lastActive;
		}
	}
}

/// <summary>在每回合开始时获得能量，你无法看清敌人意图</summary>
public sealed partial class RzdiyHex118Rune : RzdiyHexBatchRune
{
	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new EnergyVar(1)
	];

	protected override bool IsRoleAllowed(Player player) => true;

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return player == Owner ? amount + DynamicVars.Energy.BaseValue : amount;
	}

	// 意图隐藏没有模型级开关：复用原版 NIntent 的显示节点，持有符文时把意图容器透明度归零并屏蔽悬停。
	// 按本地玩家（LocalContext.GetMe）判定是否隐藏本机意图 UI；表现层改动不影响意图逻辑。
	[HarmonyPatch(typeof(NIntent), "UpdateVisuals")]
	[HextechPatch("rune.rdiy-118.intent-icon", "符文圆顶：无法看清敌人意图", Rune = typeof(RzdiyHex118Rune))]
	private static class IntentVisibilityPatch
	{
		[HarmonyPostfix]
		private static void Postfix(NIntent __instance)
		{
			try
			{
				if (!IsRuneActive())
				{
					return;
				}

				Control? holder = IntentHolderField?.GetValue(__instance) as Control;
				if (holder != null)
				{
					holder.Modulate = Colors.Transparent;
				}
			}
			catch (Exception ex)
			{
				HextechLog.Warn("Rzdiy118", $"Intent hiding failed: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}

	[HarmonyPatch(typeof(NIntent), "OnHovered")]
	[HextechPatch("rune.rdiy-118.intent-hover", "符文圆顶：无法看清敌人意图", Rune = typeof(RzdiyHex118Rune))]
	private static class IntentHoverPatch
	{
		[HarmonyPrefix]
		private static bool Prefix()
		{
			return !IsRuneActive();
		}
	}

	private static readonly FieldInfo? IntentHolderField = typeof(NIntent).GetField("_intentHolder", BindingFlags.Instance | BindingFlags.NonPublic);
	[ThreadStatic] private static ulong _lastIntentFrame;
	[ThreadStatic] private static bool _lastIntentActive;

	// NIntent.UpdateVisuals 会对每个敌人意图高频触发；同一帧只做一次本地玩家遗物查询。
	private static bool IsRuneActive()
	{
		ulong frame = Engine.GetProcessFrames();
		if (frame == _lastIntentFrame) return _lastIntentActive;
		RunState? runState = RunManager.Instance.DebugOnlyGetState();
		_lastIntentActive = runState != null && LocalContext.GetMe(runState.Players)?.GetRelic<RzdiyHex118Rune>() != null;
		_lastIntentFrame = frame;
		return _lastIntentActive;
	}
}

/// <summary>
/// 回合开始时去除所有格挡，回合结束时获得40格挡，你获得孤注一掷效果（战斗开始时无视人工制品给与，括号内容不显示）。
/// 原实现是拾取时给一张 TheGambit 牌；现按文本改为战斗开始直接施加原版 TheGambitPower（Debuff：受到未被格挡的攻击伤害即死），
/// 并用 AsyncLocal 开关 + ArtifactPower.TryModifyPowerAmountReceived 前缀，在本次施加中跳过人工制品的 Debuff 抵消（不消耗人工制品）。
/// </summary>
public sealed partial class RzdiyHex119Rune : RzdiyHexBatchRune
{
	private static readonly AsyncLocal<bool> BypassArtifactForGambit = new();

	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task BeforeCombatStart()
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		Flash();
		BypassArtifactForGambit.Value = true;
		try
		{
			TheGambitPower? applied = await PowerCmd.Apply<TheGambitPower>(new ThrowingPlayerChoiceContext(), Owner.Creature, 1m, Owner.Creature, null);
			HextechLog.Info("Rzdiy119", $"TheGambitPower applied at combat start (artifact bypass, applied={applied != null}).");
		}
		finally
		{
			BypassArtifactForGambit.Value = false;
		}
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner || Owner.Creature.IsDead)
		{
			return;
		}

		int block = Owner.Creature.Block;
		if (block > 0)
		{
			await CreatureCmd.LoseBlock(choiceContext, Owner.Creature, block, null);
		}
	}

	public override async Task BeforeTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side != Owner.Creature.Side || Owner.Creature.IsDead)
		{
			return;
		}

		await CreatureCmd.GainBlock(Owner.Creature, 40m, ValueProp.Unpowered, null);
	}

	// 只在 BeforeCombatStart 的 TheGambitPower 施加窗口内生效：让 ArtifactPower 的
	// TryModifyPowerAmountReceived 返回 false（不把本次 Debuff 的数值改成 0，也不登记为 modifier →
	// 后续 AfterModifyingPowerAmountReceived 不会 Decrement 人工制品）。其它时候原样走 Vanilla。
	[HarmonyPatch(typeof(ArtifactPower), nameof(ArtifactPower.TryModifyPowerAmountReceived))]
	private static class ArtifactBypassForGambitPatch
	{
		[HarmonyPrefix]
		private static bool Prefix(PowerModel canonicalPower, decimal amount, ref decimal modifiedAmount)
		{
			if (!BypassArtifactForGambit.Value || canonicalPower is not TheGambitPower)
			{
				return true;
			}

			modifiedAmount = amount;
			return false;
		}
	}
}

/// <summary>能量上限加一，将三张不同稀有度的随机牌加入卡组，这些牌附带永恒并且每场战斗结束后都会变化（变化不受永恒影响）</summary>
public sealed partial class RzdiyHex122Rune : RzdiyHexBatchRune
{
	private static readonly CardRarity[] RotatingRarities = [CardRarity.Common, CardRarity.Uncommon, CardRarity.Rare];

	private int[] _savedCardHashes = [];

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int[] SavedCardHashes
	{
		get => _savedCardHashes;
		set => _savedCardHashes = value ?? [];
	}

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new EnergyVar(1)
	];

	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return player == Owner ? amount + DynamicVars.Energy.BaseValue : amount;
	}

	public override async Task AfterObtained()
	{
		List<CardPileAddResult> results = [];
		List<int> hashes = [];
		for (int i = 0; i < RotatingRarities.Length; i++)
		{
			CardModel? canonical = PickCardOfRarity(RotatingRarities[i], null, "grant", i);
			if (canonical == null)
			{
				continue;
			}

			CardModel card = Owner.RunState.CreateCard(canonical, Owner);
			CardPileAddResult result = await CardPileCmd.Add(card, PileType.Deck);
			CardCmd.ApplyKeyword(result.cardAdded, CardKeyword.Eternal);
			SaveManager.Instance.MarkCardAsSeen(card);
			results.Add(result);
			hashes.Add(HashCard(result.cardAdded));
		}

		if (hashes.Count > 0)
		{
			SavedCardHashes = hashes.ToArray();
			Flash();
			CardCmd.PreviewCardPileAdd(results, 2f);
		}
	}

	public override async Task AfterCombatEnd(CombatRoom room)
	{
		if (Owner.Creature.IsDead || _savedCardHashes.Length == 0)
		{
			return;
		}

		List<CardModel> deck = Owner.Deck.Cards.ToList();
		HashSet<CardModel> used = new(ReferenceEqualityComparer.Instance);
		List<CardTransformation> transformations = [];
		for (int i = 0; i < _savedCardHashes.Length; i++)
		{
			int hash = _savedCardHashes[i];
			CardModel? card = deck.FirstOrDefault(candidate => !used.Contains(candidate) && HashCard(candidate) == hash);
			if (card == null)
			{
				continue;
			}

			// 三张牌附带永恒；原版 IsTransformable 对牌组中的永恒牌返回 false。
			// 这是本符文自己的“战斗结束变化”，不受永恒影响：临时摘掉永恒，换完牌再给新牌补回。
			bool hadEternal = card.Keywords.Contains(CardKeyword.Eternal);
			if (!card.IsTransformable && !hadEternal)
			{
				continue;
			}

			CardModel? canonical = PickCardOfRarity(card.Rarity, card, "rotate", i);
			if (canonical == null)
			{
				continue;
			}

			if (hadEternal)
			{
				CardCmd.RemoveKeyword(card, CardKeyword.Eternal);
			}

			used.Add(card);
			transformations.Add(new CardTransformation(card, Owner.RunState.CreateCard(canonical, Owner)));
		}

		if (transformations.Count == 0)
		{
			return;
		}

		Flash();
		IEnumerable<CardPileAddResult> results = await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout);
		foreach (CardPileAddResult result in results)
		{
			if (result.cardAdded != null)
			{
				CardCmd.ApplyKeyword(result.cardAdded, CardKeyword.Eternal);
			}
		}

		List<int> newHashes = results
			.Where(static result => result.cardAdded != null)
			.Select(static result => HashCard(result.cardAdded))
			.ToList();
		if (newHashes.Count > 0)
		{
			SavedCardHashes = newHashes.ToArray();
		}
	}

	private CardModel? PickCardOfRarity(CardRarity rarity, CardModel? exclude, string phase, int ordinal)
	{
		List<CardModel> pool = BuildStableCombatGenerationPool(
			Owner.Character.CardPool
				.GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint)
				.Where(card => card.Rarity == rarity
					&& card.IsAllowedInRun(Owner.RunState)
					&& (exclude == null || !card.Id.Equals(exclude.Id))));
		if (pool.Count == 0)
		{
			return null;
		}

		return HextechStableRandom.Pick(
			pool,
			(RunState)Owner.RunState,
			HextechStableRandom.CardKey,
			"rdiy-122",
			phase,
			ordinal.ToString(),
			HextechStableRandom.PlayerKey(Owner),
			Owner.RunState.TotalFloor.ToString());
	}

	private static int HashCard(CardModel card)
	{
		unchecked
		{
			uint hash = 2166136261;
			foreach (char ch in card.Id.Entry)
			{
				hash ^= ch;
				hash *= 16777619;
			}

			hash ^= (uint)card.CurrentUpgradeLevel;
			hash *= 16777619;
			hash ^= (uint)card.FloorAddedToDeck;
			hash *= 16777619;
			return (int)hash;
		}
	}
}