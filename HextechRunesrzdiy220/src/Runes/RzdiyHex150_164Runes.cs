using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Saves;

namespace HextechRunesrzdiy220;

/// <summary>「涅奥的遗产」（通用，银）：失去你的初始遗物，从涅奥事件可能给出的全部遗物里随机获得 4 个未持有的。</summary>
/// <remarks>
/// 不能只发四个名字带 Neows 的遗物：玩家在涅奥开局可能已持有其中之一（如涅奥的骨头），跳过已持有后只会新增 3 个。
/// 这里用与「巨型产业」同一口径的涅奥遗物池，排除已持有后随机 4 个；会再发遗物的涅奥遗物（如涅奥的骨头）排前面，若其奖励提前给了队列里的其他遗物，后续按已持有检查顺延补位；
/// 若前一个遗物的效果提前给了队列里的另一个，则跳过已持有项并顺延补齐，保证尽量给满 4 个。
/// </remarks>
public sealed class RzdiyHex150Rune : PackHexRune
{
	private const int NeowRelicCount = 4;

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
		List<RelicModel> queue = BuildNeowRelicQueue(Owner, GetNeowRelicPool(Owner));
		int granted = 0;
		foreach (RelicModel canonical in queue)
		{
			if (granted >= NeowRelicCount)
			{
				break;
			}

			// 前一个遗物（如涅奥的骨头、胶囊）可能已经发出队列里的遗物；已持有就顺延，避免重复。
			if (Owner.Relics.Any(owned => owned.Id == canonical.Id))
			{
				continue;
			}

			await GrantNeowRelicAsync(canonical);
			granted++;
		}
	}

	/// <summary>涅奥事件可能给出的全部遗物（与巨型产业的“涅奥遗物”同口径），排除当前已持有与不允许出现在涅奥的。</summary>
	internal static List<RelicModel> GetNeowRelicPool(Player player)
	{
		return ModelDb.Event<Neow>().AllPossibleOptions
			.Select(static option => option.Relic)
			.OfType<RelicModel>()
			.Where(relic => relic.IsAllowedAtNeow(player))
			.Where(relic => player.Relics.All(owned => owned.Id != relic.Id))
			.GroupBy(static relic => relic.Id)
			.Select(static group => group.First())
			.OrderBy(static relic => relic.Id.Entry, StringComparer.Ordinal)
			.ToList();
	}

	/// <summary>先随机选 4 个，再把其余池子按固定顺序接在后面作为顺延；会再发遗物的涅奥的骨头排最前，其奖励若提前给了队列里的其他遗物，后续按已持有检查顺延补位。</summary>
	internal static List<RelicModel> BuildNeowRelicQueue(Player player, List<RelicModel> pool)
	{
		if (pool.Count == 0)
		{
			return [];
		}

		List<RelicModel> picked = HextechStableRandom.PickDistinct(
			pool,
			NeowRelicCount,
			(RunState)player.RunState,
			static relic => relic.Id.Entry,
			"rdiy-hex150-neow-relics",
			HextechStableRandom.PlayerKey(player));
		HashSet<ModelId> pickedIds = picked.Select(static relic => relic.Id).ToHashSet();
		return
		[
			.. picked.OrderBy(static relic => relic is NeowsBones ? 0 : 1),
			.. pool.Where(relic => !pickedIds.Contains(relic.Id)).OrderBy(static relic => relic is NeowsBones ? 0 : 1)
		];
	}

	private async Task GrantNeowRelicAsync(RelicModel canonical)
	{
		RelicModel relic = ModelDb.GetById<RelicModel>(canonical.Id).ToMutable();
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

/// <summary>「升级：彼岸咆哮」（铁甲战士，金）：获得时补 1 张彼岸咆哮（原版 CardUpgradeRuneBase 的 footer 小字）；你的彼岸咆哮获得消耗。</summary>
public sealed class RzdiyHex154Rune : CardUpgradeRuneBase<HowlFromBeyond>
{
	protected override bool IsAvailableForCharacter(Player player) => PackHexRune.IsCharacterAllowed(GetType(), player);

	public override async Task AfterObtained()
	{
		await base.AfterObtained();
		Flash();
	}
}

/// <summary>「升级：轰击」（储君，金）：获得时补 1 张轰击（原版 CardUpgradeRuneBase 的 footer 小字）；你的轰击获得虚无。</summary>
public sealed class RzdiyHex155Rune : CardUpgradeRuneBase<Bombardment>
{
	protected override bool IsAvailableForCharacter(Player player) => PackHexRune.IsCharacterAllowed(GetType(), player);

	public override async Task AfterObtained()
	{
		await base.AfterObtained();
		Flash();
	}
}

/// <summary>「亡者行军」（通用，银）：将你的所有防御变化为「幽灵铠甲」。</summary>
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

/// <summary>「升级：完美打击」（铁甲战士，彩）：获得时补 1 张完美打击（原版 CardUpgradeRuneBase 的 footer 小字）；你的所有牌都视为打击。</summary>
public sealed class RzdiyHex161Rune : CardUpgradeRuneBase<PerfectedStrike>
{
	protected override bool IsAvailableForCharacter(Player player) => PackHexRune.IsCharacterAllowed(GetType(), player);

	public override async Task AfterObtained()
	{
		await base.AfterObtained();
		Flash();
	}
}

/// <summary>「鞭尸（升级：肉盾）」（铁甲战士，银，联机）：获得时补 1 张肉盾（原版 CardUpgradeRuneBase 的 footer 小字）；你的肉盾在死后依然生效。</summary>
public sealed class RzdiyHex162Rune : CardUpgradeRuneBase<Tank>, IMultiplayerOnlyHex
{
	protected override bool IsAvailableForCharacter(Player player) => PackHexRune.IsCharacterAllowed(GetType(), player);

	public override async Task AfterObtained()
	{
		await base.AfterObtained();
		Flash();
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

/// <summary>「升级：幽魂形态」（静默猎手，彩）：获得时补 1 张幽魂形态（原版 CardUpgradeRuneBase 的 footer 小字）；战斗开始时自动打出牌组里所有幽魂形态。</summary>
public sealed class RzdiyHex164Rune : CardUpgradeRuneBase<WraithForm>
{
	protected override bool IsAvailableForCharacter(Player player) => PackHexRune.IsCharacterAllowed(GetType(), player);

	public override async Task AfterObtained()
	{
		await base.AfterObtained();
		Flash();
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
