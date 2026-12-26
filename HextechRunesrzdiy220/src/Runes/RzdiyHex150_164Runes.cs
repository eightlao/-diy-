using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Saves;

namespace HextechRunesrzdiy220;

/// <summary>「涅奥的遗产」（通用，银）：失去你的初始遗物，获得涅奥的四个先古遗物。</summary>
public sealed class RzdiyHex150Rune : PackHexRune
{
	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		foreach (RelicModel starter in Owner.Character.StartingRelics.ToList())
		{
			RelicModel? owned = Owner.Relics.FirstOrDefault(relic => relic.Id == starter.Id);
			if (owned != null)
			{
				await RelicCmd.Remove(owned);
			}
		}

		Flash();
		await ObtainNeow<NeowsTalisman>();
		await ObtainNeow<NeowsTorment>();
		await ObtainNeow<NeowsBones>();
		await ObtainNeow<NeowsSacrifice>();
	}

	private async Task ObtainNeow<TRelic>() where TRelic : RelicModel
	{
		if (Owner.GetRelic<TRelic>() != null)
		{
			return;
		}

		RelicModel relic = ModelDb.Relic<TRelic>().ToMutable();
		SaveManager.Instance.MarkRelicAsSeen(relic);
		await RelicCmd.Obtain(relic, Owner);
	}
}

/// <summary>「咬人队友」（通用，金，≥3 人联机）：战斗开始时所有队友获得 4 层纸伤难愈。</summary>
public sealed class RzdiyHex151Rune : PackHexRune
{
	protected override bool IsSelectable(Player player)
	{
		return player.RunState.Players.Count >= 3 && IsNetworkMultiplayer();
	}

	public override async Task BeforeCombatStart()
	{
		foreach (Player teammate in Owner.RunState.Players)
		{
			if (teammate == Owner || teammate.Creature is not { IsAlive: true } creature)
			{
				continue;
			}

			await PowerCmd.Apply<PaperCutsPower>(new ThrowingPlayerChoiceContext(), creature, 4m, Owner.Creature, null);
		}
	}
}

/// <summary>「盲人按摩」（通用，金）：选择至多三张技能牌，将它们变化为「点穴」。</summary>
public sealed class RzdiyHex152Rune : PackHexRune
{
	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<RzdiyAcupointCard>()
	];

	public override async Task AfterObtained()
	{
		List<CardModel> candidates = Owner.Deck.Cards
			.Where(card => card.Type == CardType.Skill && card.IsTransformable)
			.ToList();
		if (candidates.Count == 0)
		{
			return;
		}

		IEnumerable<CardModel> selected = await CardSelectCmd.FromDeckGeneric(
			Owner,
			new CardSelectorPrefs(CardSelectorPrefs.TransformSelectionPrompt, Math.Min(3, candidates.Count), Math.Min(3, candidates.Count))
			{
				Cancelable = true,
				RequireManualConfirmation = true
			},
			candidates.Contains);
		List<CardTransformation> transformations = selected
			.Select(card => CardTransformUpgradeHelper.CreateFixedReplacementTransformation(card, Owner.RunState.CreateCard<RzdiyAcupointCard>(Owner)))
			.ToList();
		if (transformations.Count == 0)
		{
			return;
		}

		Flash();
		await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout);
	}
}

/// <summary>「屹然不动」（铁甲战士，金）：每当你受到未被格挡的伤害时，回复 3 点生命。</summary>
public sealed class RzdiyHex153Rune : PackHexRune
{
	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DynamicVar("Heal", 3m)
	];

	public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
	{
		if (target != Owner.Creature || result.UnblockedDamage <= 0 || Owner.Creature.IsDead)
		{
			return;
		}

		Flash();
		await CreatureCmd.Heal(Owner.Creature, DynamicVars["Heal"].BaseValue);
	}
}

/// <summary>「升级：彼岸咆哮」（通用，金）：拾起时获得一张彼岸咆哮；你的彼岸咆哮获得消耗。</summary>
public sealed class RzdiyHex154Rune : PackHexRune
{
	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<HowlFromBeyond>()
	];

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<HowlFromBeyond>(1);
	}
}

/// <summary>「升级：轰击」（通用，金）：拾起时获得一张轰击；你的轰击获得虚无。</summary>
public sealed class RzdiyHex155Rune : PackHexRune
{
	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Bombardment>()
	];

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<Bombardment>(1);
	}
}

/// <summary>「亡者行军」（通用，银）：将你的所有防御变化为亡者行军（原 幽灵铠甲）。</summary>
public sealed class RzdiyHex156Rune : PackHexRune
{
	public override bool HasUponPickupEffect => true;

	// 牌组里没有可变的防御 → 海克斯不出现（同 071 的「无打击不出现」口径）。
	protected override bool IsSelectable(Player player) => player.Deck.Cards.Any(IsTransformableDefend);

	private static bool IsTransformableDefend(CardModel card)
	{
		return card.IsTransformable && (card.Tags.Contains(CardTag.Defend) || card.Id.Entry.StartsWith("DEFEND_", StringComparison.Ordinal));
	}

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<RzdiyGhostlyArmorCard>()
	];

	public override async Task AfterObtained()
	{
		List<CardModel> defends = Owner.Deck.Cards.Where(IsTransformableDefend).ToList();
		if (defends.Count == 0)
		{
			return;
		}

		List<CardTransformation> transformations = defends
			.Select(card => CardTransformUpgradeHelper.CreateFixedReplacementTransformation(card, Owner.RunState.CreateCard<RzdiyGhostlyArmorCard>(Owner)))
			.ToList();
		Flash();
		await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout);
	}
}

/// <summary>「预备毒药」（猎人，金）：每当你丢弃一张牌，使随机一名敌人获得 2 层中毒。</summary>
public sealed class RzdiyHex157Rune : PackHexRune
{
	public override async Task AfterCardDiscarded(PlayerChoiceContext choiceContext, CardModel card)
	{
		if (card.Owner != Owner || Owner.Creature.IsDead || Owner.Creature.CombatState is not { } combatState || Owner.PlayerCombatState is not { } playerCombatState)
		{
			return;
		}

		IReadOnlyList<Creature> enemies = combatState.HittableEnemies;
		if (enemies.Count == 0)
		{
			return;
		}

		int index = HextechStableRandom.Index(
			(RunState)Owner.RunState,
			enemies.Count,
			"rzdiy-157-prepoison",
			HextechStableRandom.PlayerKey(Owner),
			playerCombatState.TurnNumber.ToString(),
			card.Id.Entry);
		Creature enemy = enemies[index];
		Flash([enemy]);
		await PowerCmd.Apply<PoisonPower>(choiceContext, enemy, 2m, Owner.Creature, null);
	}
}

/// <summary>「不朽」（亡灵契约者，金）：当奥斯提死亡时召唤 1；每触发一次，下一次额外召唤 1。</summary>
public sealed class RzdiyHex158Rune : PackHexRune
{
	private int _nextSummon = 1;

	public override Task BeforeCombatStart()
	{
		_nextSummon = 1;
		return Task.CompletedTask;
	}

	public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature target, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
	{
		if (wasRemovalPrevented || Owner.Creature.IsDead || target.Monster is not Osty)
		{
			return;
		}

		int count = _nextSummon;
		_nextSummon += 1;
		Flash();
		await OstyCmd.Summon(choiceContext, Owner, count, this);
	}
}

/// <summary>「高效电容」（故障机器人，彩）：每当你失去 1 点能量，生成 1 个闪电充能球。</summary>
public sealed class RzdiyHex159Rune : PackHexRune
{
	public override async Task AfterEnergySpent(CardModel card, int amount)
	{
		if (card.Owner != Owner || Owner.Creature.IsDead || amount <= 0)
		{
			return;
		}

		Flash();
		for (int i = 0; i < amount; i++)
		{
			await OrbCmd.Channel<LightningOrb>(new ThrowingPlayerChoiceContext(), Owner);
		}
	}
}

/// <summary>「亡魂唤起」（亡灵契约者，金）：每当你打出一张虚无牌，生成一张灵魂并放入抽牌堆。</summary>
public sealed class RzdiyHex160Rune : PackHexRune
{
	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		CardModel card = cardPlay.Card;
		if (card.Owner != Owner
			|| Owner.Creature.IsDead
			|| !card.Keywords.Contains(CardKeyword.Ethereal)
			|| card.CombatState is not { } combatState)
		{
			return;
		}

		Flash();
		CardModel soul = combatState.CreateCard<Soul>(Owner);
		await CardPileCmd.Add(soul, PileType.Draw);
	}
}

/// <summary>「升级：完美打击」（铁甲战士，彩）：拾起时获得一张完美打击；你的所有牌都视为打击。</summary>
public sealed class RzdiyHex161Rune : PackHexRune
{
	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<PerfectedStrike>()
	];

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<PerfectedStrike>(1);
	}
}

/// <summary>「鞭尸（升级：肉盾）」（铁甲战士，银，联机）：拾起时获得一张肉盾；你的肉盾在死后依然生效。</summary>
public sealed class RzdiyHex162Rune : PackHexRune, IMultiplayerOnlyHex
{
	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Tank>()
	];

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<Tank>(1);
	}
}

/// <summary>「同化」（故障机器人，金，联机）：当你生成充能球时，你的所有队友也生成同样的充能球。</summary>
public sealed class RzdiyHex163Rune : PackHexRune, IMultiplayerOnlyHex
{
	private bool _duplicatingOrb;

	public override async Task AfterOrbChanneled(PlayerChoiceContext choiceContext, Player player, OrbModel orb)
	{
		if (_duplicatingOrb || player != Owner || Owner.Creature.IsDead)
		{
			return;
		}

		ModelId orbId = orb.Id;
		OrbModel? canonicalOrb = orbId == ModelId.none ? null : ModelDb.GetByIdOrNull<OrbModel>(orbId);
		if (canonicalOrb == null)
		{
			return;
		}

		List<Player> teammates = Owner.RunState.Players.Where(other => other != Owner && other.Creature.IsAlive).ToList();
		if (teammates.Count == 0)
		{
			return;
		}

		Flash();
		_duplicatingOrb = true;
		try
		{
			foreach (Player teammate in teammates)
			{
				await OrbCmd.Channel(choiceContext, canonicalOrb.ToMutable(), teammate);
			}
		}
		finally
		{
			_duplicatingOrb = false;
		}
	}
}

/// <summary>「升级：幽魂形态」（静默猎手，彩）：拾起时获得一张幽魂形态；战斗开始时自动打出牌组里所有幽魂形态。</summary>
public sealed class RzdiyHex164Rune : PackHexRune
{
	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<WraithForm>()
	];

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<WraithForm>(1);
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner || Owner.PlayerCombatState is not { TurnNumber: 1 } combatState)
		{
			return;
		}

		foreach (CardModel form in combatState.AllCards.Where(static card => card is WraithForm).ToList())
		{
			await CardCmd.AutoPlay(choiceContext, form, null);
		}
	}
}
