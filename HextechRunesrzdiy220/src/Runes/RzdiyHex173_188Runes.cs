using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunesrzdiy220;

/// <summary>「毒蛇之吻」（静默猎手，银）：每场战斗首次受到未被格挡的伤害时，将其一半转化为对来源的中毒；你的回合开始时额外获得 1 点能量。</summary>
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
		if (target != Owner.Creature || _triggeredThisCombat || result.UnblockedDamage <= 0)
		{
			return;
		}

		_triggeredThisCombat = true;
		if (dealer is { Side: CombatSide.Enemy })
		{
			int poison = Math.Max(1, result.UnblockedDamage / 2);
			Flash([dealer]);
			await PowerCmd.Apply<PoisonPower>(choiceContext, dealer, poison, Owner.Creature, null);
		}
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

/// <summary>「悲伤手风琴」（愚者，银）：战斗开始时选择两张牌变化为悲伤；你的回合开始时额外获得 1 点能量。</summary>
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
		if (_transformed)
		{
			return;
		}

		_transformed = true;
		List<CardModel> candidates = Owner.Deck.Cards.Where(static card => card.IsTransformable).ToList();
		if (candidates.Count == 0)
		{
			return;
		}

		IEnumerable<CardModel> selected = await CardSelectCmd.FromDeckGeneric(
			Owner,
			new CardSelectorPrefs(CardSelectorPrefs.TransformSelectionPrompt, 1, Math.Min(2, candidates.Count))
			{
				Cancelable = false,
				RequireManualConfirmation = true
			},
			candidates.Contains);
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

/// <summary>「嘹亮号」（愚者，金）：每当你获得全部旋律，消耗手牌中所有状态牌并移除你身上的所有负面效果。</summary>
public sealed class RzdiyHex176Rune : PackHexRune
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

		if (MelodyCmd.AllMelodiesCompletion(cardPlay) is not int completion
			|| !_paid.Add((combatState.TurnNumber, completion)))
		{
			return;
		}

		Flash();
		foreach (CardModel card in combatState.Hand.Cards.Where(static card => card.Type == CardType.Status).ToList())
		{
			await CardCmd.Exhaust(choiceContext, card, causedByEthereal: false, skipVisuals: true);
		}

		foreach (PowerModel power in Owner.Creature.Powers.Where(static power => power.Type == PowerType.Debuff).ToList())
		{
			await PowerCmd.Remove(power);
		}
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

/// <summary>「递归」（故障机器人，金）：每回合首次充能球满时，获得一张带消耗的递归+。</summary>
public sealed class RzdiyHex180Rune : PackHexRune
{
	private bool _triggeredThisTurn;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<RzdiyRecursionCard>()
	];

	public override async Task AfterOrbChanneled(PlayerChoiceContext choiceContext, Player player, OrbModel orb)
	{
		if (player != Owner || Owner.Creature.IsDead || Owner.PlayerCombatState is not { OrbQueue: { } queue })
		{
			return;
		}

		EnsureTurnScopedStateCurrent(() => _triggeredThisTurn = false);
		if (queue.Capacity <= 0 || queue.Orbs.Count < queue.Capacity || !TryConsumeTurnProc(ref _triggeredThisTurn))
		{
			return;
		}

		Flash();
		CardModel card = Owner.Creature.CombatState!.CreateCard<RzdiyRecursionCard>(Owner);
		card.AddKeyword(CardKeyword.Exhaust);
		CardCmd.Upgrade(card, CardPreviewStyle.None);
		await CardPileCmd.Add(card, PileType.Hand);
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

/// <summary>「璠祭」（铁甲战士，银）：拾起时获得一张璠祭。</summary>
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

/// <summary>「同生共死」（联机，彩）：回合开始时，若仍有玩家存活，将所有死亡的玩家以生命上限 50% 的生命复活。</summary>
public sealed class RzdiyHex187Rune : PackHexRune, IMultiplayerOnlyHex
{
	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		List<Player> players = Owner.RunState.Players.ToList();
		if (!players.Any(static p => p.Creature.IsAlive))
		{
			return;
		}

		foreach (Player dead in players.Where(static p => p.Creature.IsDead).ToList())
		{
			try
			{
				Flash([dead.Creature]);
				await CreatureCmd.Heal(dead.Creature, Math.Max(1m, Math.Ceiling(dead.Creature.MaxHp * 0.5m)));
				RestoreCombatCardsIfEmpty(dead);
			}
			catch (Exception ex)
			{
				PackLog.Warn("RzdiyHex187", $"同生共死 revive failed: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}

	// 玩家死亡时原版 HandlePlayerDeath → RemoveDeadPlayerCardsFromCombat 会把其战斗牌全移除；
	// 复活后如果没有牌就什么也做不了 → 按原版战斗开始的方式把牌组重新克隆进抽牌堆。
	private static void RestoreCombatCardsIfEmpty(Player player)
	{
		if (!player.Creature.IsAlive || player.PlayerCombatState is not { } combatCards || player.Creature.CombatState is not { } combatState)
		{
			return;
		}

		int remaining = combatCards.Hand.Cards.Count + combatCards.DrawPile.Cards.Count + combatCards.DiscardPile.Cards.Count
			+ combatCards.ExhaustPile.Cards.Count + combatCards.PlayPile.Cards.Count;
		if (remaining > 0)
		{
			return;
		}

		player.PopulateCombatState(player.RunState.Rng.Shuffle, combatState);
	}

	internal static async Task ReviveDeadPlayersAsync(IRunState runState)
	{
		List<Player> players = runState.Players.ToList();
		if (!players.Any(static p => p.Creature.IsAlive))
		{
			return;
		}

		foreach (Player dead in players.Where(static p => p.Creature.IsDead).ToList())
		{
			try
			{
				await CreatureCmd.Heal(dead.Creature, Math.Max(1m, Math.Ceiling(dead.Creature.MaxHp * 0.5m)));
				RestoreCombatCardsIfEmpty(dead);
			}
			catch (Exception ex)
			{
				PackLog.Warn("RzdiyHex187", $"同生共死 revive failed: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}

	// 持有者自己死了 → 其遗物随玩家被 DeactivateHooks 不再进 Hook 监听，原 AfterPlayerTurnStart 不会触发。
	// 只要仍有存活玩家持有这枚海克斯（别的玩家也拿到过），就在任意玩家回合开始时照常触发。
	[HarmonyPatch(typeof(Hook), nameof(Hook.AfterPlayerTurnStart))]
	[PackPatch("rune.rzdiy-187.revive-owner-dead", "同生共死：持有者已死时仍触发")]
	private static class OwnerDeadRevivePatch
	{
		[HarmonyPostfix]
		private static void Postfix(ICombatState combatState, ref Task __result)
		{
			__result = AfterAsync(__result, combatState);
		}

		private static async Task AfterAsync(Task original, ICombatState combatState)
		{
			await original;
			IRunState runState = combatState.RunState;
			if (runState.Players.All(static p => p.Creature.IsDead))
			{
				return;
			}

			bool anyOwner = runState.Players.Any(static p => p.Relics.Any(static r => r is RzdiyHex187Rune));
			bool aliveOwner = runState.Players.Any(static p => p.Creature.IsAlive && p.Relics.Any(static r => r is RzdiyHex187Rune));
			if (anyOwner && !aliveOwner)
			{
				await ReviveDeadPlayersAsync(runState);
			}
		}
	}
}

/// <summary>「五重战神」（通用，金）：战斗开始时，从七种效果中随机获得一种，再重复 5 次。</summary>
public sealed class RzdiyHex188Rune : PackHexRune
{
	public override async Task BeforeCombatStart()
	{
		try
		{
			for (int i = 0; i < 6; i++)
			{
				int pick = HextechStableRandom.Index(
					(RunState)Owner.RunState, 7, "rzdiy-188-wargod", HextechStableRandom.PlayerKey(Owner), i.ToString());
				await ApplyPick(pick);
			}
		}
		catch (Exception ex)
		{
			PackLog.Warn("RzdiyHex188", $"五重战神 apply failed: {ex.GetType().Name}: {ex.Message}");
		}
	}

	private Task ApplyPick(int pick)
	{
		PlayerChoiceContext context = new ThrowingPlayerChoiceContext();
		return pick switch
		{
			0 => PowerCmd.Apply<RzdiyBrutalityPower>(context, Owner.Creature, 1m, Owner.Creature, null),
			1 => PowerCmd.Apply<AggressionPower>(context, Owner.Creature, 1m, Owner.Creature, null),
			2 => PowerCmd.Apply<RzdiyStudyPower>(context, Owner.Creature, 1m, Owner.Creature, null),
			3 => PowerCmd.Apply<ToolsOfTheTradePower>(context, Owner.Creature, 1m, Owner.Creature, null),
			4 => PowerCmd.Apply<MachineLearningPower>(context, Owner.Creature, 1m, Owner.Creature, null),
			5 => PowerCmd.Apply<CallOfTheVoidPower>(context, Owner.Creature, 1m, Owner.Creature, null),
			_ => PowerCmd.Apply<EnnuiPower>(context, Owner.Creature, 1m, Owner.Creature, null)
		};
	}
}
