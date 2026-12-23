using Godot;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Runs.History;
using MegaCrit.Sts2.Core.Saves;

namespace HextechRunes;

/// <summary>获得时可以移除牌组中一半的牌，每移除一张获得3点最大生命</summary>
public sealed partial class RzdiyHex051Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		int maxRemoval = Owner.Deck.Cards.Count / 2;
		if (maxRemoval <= 0)
		{
			return;
		}

		IEnumerable<CardModel> chosen = await CardSelectCmd.FromDeckForRemoval(
			Owner,
			new CardSelectorPrefs(CardSelectorPrefs.RemoveSelectionPrompt, 0, maxRemoval)
			{
				Cancelable = true,
				RequireManualConfirmation = true
			});
		List<CardModel> cards = chosen.Take(maxRemoval).ToList();
		if (cards.Count == 0)
		{
			return;
		}

		Flash();
		foreach (CardModel card in cards)
		{
			await CardPileCmd.RemoveFromDeck(card);
			await CreatureCmd.GainMaxHp(Owner.Creature, 3m);
		}
	}
}

/// <summary>为牌组中没有附魔的牌添加附魔：播种。为之后所有的卡牌奖励附魔：播种。</summary>
public sealed partial class RzdiyHex052Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	public override Task AfterObtained()
	{
		RzdiyHexSownHelper.EnchantDeck(Owner);
		Flash();
		return Task.CompletedTask;
	}

	public override bool TryModifyCardRewardOptionsLate(Player player, List<CardCreationResult> cardRewards, CardCreationOptions options)
	{
		return player == Owner && RzdiyHexSownHelper.TryEnchantRewardOptions(Owner, cardRewards, this);
	}
}

/// <summary>移除该符文，随机获取八个白银阶海克斯符文。</summary>
public sealed partial class RzdiyHex053Rune : RzdiyHexBatchRune
{
	private const int SilverRuneCount = 8;

	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Player owner = Owner;
		Flash();
		await RelicCmd.Remove(this);
		List<Type> candidates = RzdiyHexCrossCharacterSupport.GetSelectableRuneTypesForRarity(owner, HextechRarityTier.Silver);
		await RzdiyHexCrossCharacterSupport.ObtainRandomRunes(owner, candidates, SilverRuneCount, "rzdiy-hex053-fission");
	}
}

internal static class RzdiyHexSownHelper
{
	private const decimal EnchantAmount = 1m;

	internal static void EnchantDeck(Player owner)
	{
		EnchantmentModel canonical = ModelDb.Enchantment<Sown>();
		foreach (CardModel card in owner.Deck.Cards.ToList())
		{
			if (card.Enchantment != null || !canonical.CanEnchant(card))
			{
				continue;
			}

			CardCmd.Enchant<Sown>(card, EnchantAmount);
		}
	}

	internal static bool TryEnchantRewardOptions(Player owner, List<CardCreationResult> cardRewards, RelicModel source)
	{
		EnchantmentModel canonical = ModelDb.Enchantment<Sown>();
		bool changed = false;
		foreach (CardCreationResult cardReward in cardRewards)
		{
			CardModel card = cardReward.Card;
			if (card.Enchantment != null || !canonical.CanEnchant(card))
			{
				continue;
			}

			CardModel enchanted = owner.RunState.CloneCard(card);
			CardCmd.Enchant<Sown>(enchanted, EnchantAmount);
			cardReward.ModifyCard(enchanted, source);
			changed = true;
		}

		return changed;
	}
}

/// <summary>随机获得三个普通遗物</summary>
public sealed partial class RzdiyHex054Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Flash();
		for (int i = 0; i < 3; i++)
		{
			RelicModel relic = RelicFactory.PullNextRelicFromFront(Owner, RelicRarity.Common).ToMutable();
			SaveManager.Instance.MarkRelicAsSeen(relic);
			await RelicCmd.Obtain(relic, Owner);
		}
	}
}

/// <summary>回合开始时所有玩家获得两点敏捷，敌人全体获得一点力量</summary>
public sealed partial class RzdiyHex055Rune : RzdiyHexBatchRune
{
	// 2026-12-23 round156：xlsx C87 归类改为“通用（联机专属）”；单机不进入选池/发放。
	protected override bool IsRoleAllowed(Player player) => IsNetworkMultiplayer();

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner || Owner.Creature.IsDead || Owner.Creature.CombatState is not HextechCombatState combatState)
		{
			return;
		}

		// 2026-12-23 round155：E87 改为“所有玩家获得两点敏捷”（不再只给 Owner）。
		List<Creature> targets = combatState.Players
			.Where(static target => target.Creature != null && target.Creature.IsAlive)
			.OrderBy(static target => target.NetId)
			.Select(static target => target.Creature)
			.ToList();

		Flash();
		foreach (Creature target in targets)
		{
			try
			{
				await PowerCmd.Apply<DexterityPower>(choiceContext, target, 2m, Owner.Creature, null);
			}
			catch (Exception ex)
			{
				HextechLog.Warn("RzdiyHex055", $"all-player dexterity apply failed: target={target.CombatId} error={ex.GetType().Name}: {ex.Message}");
			}
		}

		foreach (Creature enemy in combatState.Enemies.Where(static e => !e.IsDead).ToList())
		{
			await PowerCmd.Apply<StrengthPower>(choiceContext, enemy, 1m, Owner.Creature, null);
		}
	}
}

/// <summary>你的所有牌打出后都会回到抽牌堆顶</summary>
public sealed partial class RzdiyHex056Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	// 所有己方牌（含原版会进弃牌堆/消耗堆/能力牌离场的牌）的结算去向都改成抽牌堆顶。
	public override (PileType, CardPilePosition) ModifyCardPlayResultPileTypeAndPositionCompat(
		CardModel card, bool isAutoPlay, ResourceInfo resources, PileType pileType, CardPilePosition position)
	{
		if (card.IsCanonical || card.Owner != Owner)
		{
			return (pileType, position);
		}

		return (PileType.Draw, CardPilePosition.Top);
	}
}

/// <summary>掉落遗物时，有50%概率替换为黑星</summary>
public sealed partial class RzdiyHex057Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	// 战后/宝箱等房间奖励里出现的遗物奖励逐项做稳定 50% 判定；命中则整项替换为黑星。
	public override bool TryModifyRewards(Player player, List<Reward> rewards, AbstractRoom? room)
	{
		if (player != Owner || Owner.Creature.IsDead)
		{
			return false;
		}

		RunState runState = (RunState)Owner.RunState;
		bool changed = false;
		for (int i = 0; i < rewards.Count; i++)
		{
			if (rewards[i] is not RelicReward)
			{
				continue;
			}

			int roll = HextechStableRandom.IndexFromRawParts(
				100,
				runState.Rng.StringSeed,
				"rdiy-hex057",
				runState.CurrentActIndex.ToString(),
				runState.TotalFloor.ToString(),
				HextechStableRandom.PlayerKey(player),
				i.ToString());
			if (roll >= 50)
			{
				continue;
			}

			rewards[i] = new RelicReward(ModelDb.Relic<BlackStar>().ToMutable(), player);
			changed = true;
		}

		return changed;
	}
}

/// <summary>商店删牌价格不再增长，每当你删牌时获得50金币与3最大生命</summary>
public sealed partial class RzdiyHex058Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task BeforeCardRemoved(CardModel card)
	{
		if (card.Owner != Owner)
		{
			return;
		}

		Flash();
		await PlayerCmd.GainGold(50, Owner);
		await CreatureCmd.GainMaxHp(Owner.Creature, 3m);
	}

	// 原版 MerchantCardRemovalEntry.CalcCost = 基础价 + PriceIncrease * 已删次数。
	// 持有本符文时在 CalcCost 之后扣掉增长量，令 _cost 恒为首次删牌价（基础价）；
	// 其余商店折扣/加价照常基于这个基础价结算，与折扣/加价的钩子顺序无关。
	[HextechPatch("rzdiy-hex058.removal-price", "回收利用", Rune = typeof(RzdiyHex058Rune))]
	[HarmonyPatch(typeof(MerchantCardRemovalEntry), nameof(MerchantCardRemovalEntry.CalcCost))]
	private static class RzdiyHex058NoPriceGrowthPatch
	{
		[HarmonyPostfix]
		private static void Postfix(MerchantCardRemovalEntry __instance)
		{
			Player player = __instance.Player;
			if (player.GetRelic<RzdiyHex058Rune>() == null)
			{
				return;
			}

			int used = player.ExtraFields.CardShopRemovalsUsed;
			if (used <= 0)
			{
				return;
			}

			FieldInfo? costField = typeof(MerchantEntry).GetField("_cost", BindingFlags.Instance | BindingFlags.NonPublic);
			if (costField?.GetValue(__instance) is int current)
			{
				costField.SetValue(__instance, Math.Max(0, current - MerchantCardRemovalEntry.PriceIncrease * used));
			}
		}
	}
}

/// <summary>若场上只有一个敌人时，玻璃球造成的伤害翻倍</summary>
public sealed partial class RzdiyHex059Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => IsDefectPlayer(player);

	// 玻璃球 PassiveVal/EvokeVal 都会经过 ModifyOrbValue；仅存活敌人数恰为 1 时翻倍。
	public override decimal ModifyOrbValue(OrbModel orb, decimal value)
	{
		if (value <= 0m || orb.IsCanonical || orb is not GlassOrb || orb.Owner != Owner)
		{
			return value;
		}

		HextechCombatState? combatState = Owner.Creature.CombatState;
		if (combatState == null)
		{
			return value;
		}

		int aliveEnemies = combatState.Enemies.Count(static e => !e.IsDead);
		return aliveEnemies == 1 ? value * 2m : value;
	}
}

/// <summary>每当你激发一个充能球时，随机获得3点临时敏捷或3点临时力量</summary>
public sealed partial class RzdiyHex060Rune : RzdiyHexBatchRune
{
	private int _evokeOrdinal;

	protected override bool IsRoleAllowed(Player player) => IsDefectPlayer(player);


	public override Task BeforeCombatStart()
	{
		_evokeOrdinal = 0;
		return Task.CompletedTask;
	}

	public override async Task AfterOrbEvoked(PlayerChoiceContext choiceContext, OrbModel orb, IEnumerable<Creature> targets)
	{
		if (Owner.Creature.IsDead || orb.IsCanonical || orb.Owner != Owner)
		{
			return;
		}

		int ordinal = _evokeOrdinal++;
		RunState runState = (RunState)Owner.RunState;
		bool strength = HextechStableRandom.Index(
			runState,
			2,
			"rdiy-hex060",
			HextechStableRandom.PlayerKey(Owner),
			(Owner.Creature.CombatState?.RoundNumber ?? 0).ToString(),
			ordinal.ToString(),
			orb.Id.Entry) == 1;

		Flash();
		if (strength)
		{
			await PowerCmd.Apply<RzdiyHex060TemporaryStrengthPower>(choiceContext, Owner.Creature, 3m, Owner.Creature, null);
		}
		else
		{
			await PowerCmd.Apply<RzdiyHex060TemporaryDexterityPower>(choiceContext, Owner.Creature, 3m, Owner.Creature, null);
		}
	}

	// 自定义临时力量/敏捷 Power 没有独立图标资源：复用原版力量/敏捷图标，避免 UI 取到空贴图。
	[HextechPatch("rzdiy-hex060.power-icon", "核心充能", Rune = typeof(RzdiyHex060Rune))]
	[HarmonyPatch(typeof(PowerModel), "Icon", MethodType.Getter)]
	private static class RzdiyHex060PowerIconPatch
	{
		[HarmonyPostfix]
		private static void Postfix(PowerModel __instance, ref Texture2D __result)
		{
			if (__instance is RzdiyHex060TemporaryDexterityPower)
			{
				__result = ModelDb.Power<DexterityPower>().Icon;
			}
			else if (__instance is RzdiyHex060TemporaryStrengthPower)
			{
				__result = ModelDb.Power<StrengthPower>().Icon;
			}
		}
	}
}

/// <summary>等离子充能球被激发时，额外增加一点能量上限</summary>
public sealed partial class RzdiyHex061Rune : RzdiyHexBatchRune
{
	private int _bonusMaxEnergy;

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedBonusMaxEnergy
	{
		get => _bonusMaxEnergy;
		set
		{
			_bonusMaxEnergy = Math.Max(0, value);
			InvokeDisplayAmountChanged();
		}
	}

	public override bool ShowCounter => true;

	public override int DisplayAmount => IsCanonical ? 0 : _bonusMaxEnergy;

	protected override bool IsRoleAllowed(Player player) => IsDefectPlayer(player);

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return player == Owner ? amount + _bonusMaxEnergy : amount;
	}

	public override Task AfterOrbEvoked(PlayerChoiceContext choiceContext, OrbModel orb, IEnumerable<Creature> targets)
	{
		if (orb.IsCanonical || orb is not PlasmaOrb || orb.Owner != Owner || Owner.Creature.IsDead)
		{
			return Task.CompletedTask;
		}

		SavedBonusMaxEnergy++;
		Flash();
		return Task.CompletedTask;
	}
}

/// <summary>获得铲子，你现在能在挖掘的时候挖掘出所有遗物，本层额外增加一层全是篝火的节点</summary>
public sealed partial class RzdiyHex062Rune : RzdiyHexBatchRune
{
	// 本层额外 +1 层全是篝火的节点：用 HextechNodeActMap.AppendRestSiteLayersBeforeBoss 在 Boss 前逐层追加；
	// 与极速追杀/会员卡共用同一 HextechNodeActMap 包装器（先 Elite 层，再 RestSite 层，最后会员卡商店）。选到时若尚在出生点则同 seed 重生本幕地图。
	private const string MapKey = "rdiy-062-rest-site";

	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Flash();
		if (Owner.GetRelic<Shovel>() == null)
		{
			await RelicBundleGrantHelper.GrantRelics(Owner, [typeof(Shovel)]);
		}

		await RefreshCurrentActMapAsync();
	}

	// 地图类效果在选海克斯时地图已生成：仍在出生点（未走过任何节点）时同 seed 重生本幕地图。
	private async Task RefreshCurrentActMapAsync()
	{
		try
		{
			RunState runState = (RunState)Owner.RunState;
			if (runState.Map is not (StandardActMap or HextechNodeActMap or SpoilsActMap or RzdiyExtraShopActMap))
			{
				return;
			}

			if (runState.VisitedMapCoords.Any(static coord => coord.row > 0))
			{
				return;
			}

			if (runState.CurrentMapCoord is { } coord && coord.row > 0)
			{
				return;
			}

			await RunManager.Instance.GenerateMap();
		}
		catch (Exception ex)
		{
			HextechLog.Warn("RzdiyHex062", $"current act map refresh skipped: {ex.GetType().Name}: {ex.Message}");
		}
	}

	public override ActMap ModifyGeneratedMap(IRunState runState, ActMap map, int actIndex)
	{
		if (runState.Players.All(static p => p.GetRelic<RzdiyHex062Rune>() == null))
		{
			return map;
		}

		if (map is StandardActMap or SpoilsActMap)
		{
			// 先让本体三张地图海克斯照常叠加（含极速追杀 2 层 Elite），再由本枚符文额外补 1 层全是篝火的 RestSite 节点。
			// SpoilsActMap（藏宝图）也需要包一层 HextechNodeActMap 后才好追加节点（保留原 central Treasure 顺序）。
			map = HextechMapAugmentation.Apply(runState, map, actIndex);
		}

		HextechNodeActMap? nodeMap = map as HextechNodeActMap;
		if (nodeMap == null)
		{
			if (map is not (StandardActMap or SpoilsActMap))
			{
				return map;
			}

			nodeMap = new HextechNodeActMap(map);
		}

		AddRestSiteNodes(nodeMap);
		return nodeMap;
	}

	private static void AddRestSiteNodes(HextechNodeActMap map)
	{
		string layerKey = MapKey + "-layers";
		if (map.HasApplied(layerKey))
		{
			return;
		}

		// 2026-12-21：从“补 2 个火堆节点”改为“在 Boss 前追加 1 层全是篝火的节点”。
		// 与极速追杀用同一种逐层同列延伸：先由 HextechMapAugmentation.Apply 叠完 2 层 Elite，
		// 这里在其后继续叠 1 层 RestSite，最后才由 ModifyGeneratedMapLate 的会员卡商店接 Boss。
		int added = map.AppendRestSiteLayersBeforeBoss(1, layerKey);
		HextechLog.Info("RzdiyHex062", $"extra rest-site layers added={added}");
	}



	// 挖掘：持有本符文时，候选池改为“所有遗物”（所有稀有度，含先古/事件/起始遗物，排除已持有与海克斯内容），
	// 不再走 RelicFactory 的遗物奖励稀有度权重。
	[HextechPatch("rzdiy-hex062.dig-all-relics", "宝藏发掘", Rune = typeof(RzdiyHex062Rune))]
	[HarmonyPatch(typeof(DigRestSiteOption), nameof(DigRestSiteOption.OnSelect))]
	private static class RzdiyHex062DigPatch
	{
		[HarmonyPrefix]
		private static bool Prefix(DigRestSiteOption __instance, ref Task<bool> __result)
		{
			Player? owner = typeof(RestSiteOption)
				.GetProperty("Owner", BindingFlags.Instance | BindingFlags.NonPublic)?
				.GetValue(__instance) as Player;
			if (owner?.GetRelic<RzdiyHex062Rune>() == null)
			{
				return true;
			}

			__result = DigAnyRelicAsync(owner);
			return false;
		}
	}

	private static async Task<bool> DigAnyRelicAsync(Player player)
	{
		RunState runState = (RunState)player.RunState;
		List<RelicModel> candidates = BuildDigPool(player, runState);
		if (candidates.Count == 0)
		{
			return false;
		}

		int index = HextechStableRandom.Index(
			runState,
			candidates.Count,
			"rdiy-hex062-dig",
			HextechStableRandom.PlayerKey(player),
			runState.CurrentActIndex.ToString(),
			runState.TotalFloor.ToString());
		RelicModel relic = candidates[index];
		SaveManager.Instance.MarkRelicAsSeen(relic);
		await RelicCmd.Obtain(relic, player);
		return true;
	}

	// 2026-12-21：仅用 HextechRunesApi.IsHextechRelic 会漏掉「海克斯遗物」标签的 managed 内容
	// （尤其外部拓展包经 RegisterEventRelic 登记的事件遗物）。这里再取 HextechCatalog.IsHextechManagedRelic，
	// 把检视面板会显示「海克斯遗物」标签的遗物从挖掘池里全部隔离。
	private static bool IsHextechTaggedRelic(RelicModel relic)
	{
		if (relic is HextechRelicBase || HextechRunesApi.IsHextechRelic(relic))
		{
			return true;
		}

		try
		{
			if (_isHextechManagedRelicMethod == null)
			{
				Type? catalog = typeof(HextechRelicBase).Assembly.GetType("HextechRunes.HextechCatalog");
				_isHextechManagedRelicMethod = catalog?.GetMethod(
					"IsHextechManagedRelic",
					BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
					null,
					[typeof(RelicModel)],
					null);
			}

			return _isHextechManagedRelicMethod?.Invoke(null, [relic]) is true;
		}
		catch (Exception ex)
		{
			HextechLog.Warn("RzdiyHex062", $"managed hextech relic check failed: {relic.Id.Entry} {ex.GetType().Name}: {ex.Message}");
			return false;
		}
	}

	private static MethodInfo? _isHextechManagedRelicMethod;

	private static List<RelicModel> BuildDigPool(Player player, RunState runState)
	{
		// 2026-12-21 round108：确认商店遗物（RelicRarity.Shop，31 种）本来就在 ModelDb.AllRelics 里；
		// 这里再把 Shop 稀有度显式并入候选（按 Id 去重，无行为变化，防上游以后把 AllRelics 的商店池拆出去）。
		// 仍保留 IsAllowed(runState)：Blitz 禁止名单 / 三幕末期下架等原版规则照旧生效。
		IEnumerable<RelicModel> shopCandidates = ModelDb.AllRelics
			.Where(static relic => relic.Rarity == RelicRarity.Shop);
		IEnumerable<RelicModel> digCandidates = ModelDb.AllRelics
			.Where(static relic => relic.Rarity != RelicRarity.None)
			.Concat(shopCandidates)
			.GroupBy(static relic => relic.Id)
			.Select(static group => group.First())
			.OrderBy(static relic => relic.Id.Entry, StringComparer.Ordinal);
		List<RelicModel> pool = [];
		foreach (RelicModel canonical in digCandidates)
		{
			if (IsHextechTaggedRelic(canonical)
				|| !canonical.IsAllowed(runState)
				|| player.Relics.Any(owned => owned.Id == canonical.Id))
			{
				continue;
			}

			RelicModel mutable = canonical.ToMutable();
			if (!RzdiyAncientRelicSupport.Prepare(mutable, player, runState))
			{
				continue;
			}

			pool.Add(mutable);
		}

		int shopCount = pool.Count(static relic => relic.Rarity == RelicRarity.Shop);
		HextechLog.Info("RzdiyHex062", $"dig pool built: total={pool.Count} shop={shopCount}");
		if (shopCount == 0)
		{
			HextechLog.Warn("RzdiyHex062", "dig pool contains 0 shop-rarity relics; check ModelDb.AllRelics / IsAllowed");
		}

		return pool;
	}
}



/// <summary>现在商人会售卖先古遗物(价格500～999不等，涅奥的100～250)</summary>
public sealed partial class RzdiyHex063Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	private static HashSet<string>? _neowRelicIds;

	// “涅奥的”遗物 = 涅奥事件所有可能给出的遗物（即 NeowsBones 所说的“涅奥遗物”），不只是 4 件名字带“涅奥的”的遗物。
	private static HashSet<string> NeowRelicIds
	{
		get
		{
			if (_neowRelicIds != null)
			{
				return _neowRelicIds;
			}

			HashSet<string> ids = ModelDb.Event<Neow>()
				.AllPossibleOptions
				.Select(static option => option.Relic)
				.OfType<RelicModel>()
				.Select(static relic => relic.Id.Entry)
				.ToHashSet(StringComparer.Ordinal);
			return _neowRelicIds = ids;
		}
	}

	private static bool IsNeowRelic(RelicModel relic)
	{
		return NeowRelicIds.Contains(relic.Id.Entry);
	}

	// 先古遗物原版 MerchantCost 为 999999999（不卖）。这里给持有者商店里的先古遗物定价：
	// 普通先古 500~999，涅奥事件的那批先古遗物（NeowRelicIds）100~250；按模型与幕确定性定价，UI 重绘不跳价。
	public override decimal ModifyMerchantPrice(Player player, MerchantEntry entry, decimal cost)
	{
		if (player != Owner || entry is not MerchantRelicEntry relicEntry || relicEntry.Model is not { } relic || relic.Rarity != RelicRarity.Ancient)
		{
			return cost;
		}

		RunState runState = (RunState)player.RunState;
		bool neow = IsNeowRelic(relic);
		int low = neow ? 100 : 500;
		int span = neow ? 151 : 500;
		int roll = HextechStableRandom.IndexFromRawParts(
			span,
			runState.Rng.StringSeed,
			"rdiy-hex063-price",
			runState.CurrentActIndex.ToString(),
			HextechStableRandom.PlayerKey(player),
			relic.Id.Entry);
		return low + roll;
	}

	// 原版 GetDefaultRelicEntries 私有静态：普通商店创建时用它生成 3 个遗物货位。
	// 持有本符文时保留原版 2 个普通/商店货位，只把第 1 个随机位换成先古遗物（不是整店只卖先古）。
	[HextechPatch("rzdiy-hex063.ancient-shop", "巨型产业", Rune = typeof(RzdiyHex063Rune))]
	[HarmonyPatch(typeof(MerchantInventory), "GetDefaultRelicEntries", typeof(Player))]
	private static class RzdiyHex063AncientShopPatch
	{
		[HarmonyPrefix]
		private static bool Prefix(Player player, ref List<MerchantRelicEntry> __result)
		{
			if (player.GetRelic<RzdiyHex063Rune>() == null)
			{
				return true;
			}

			// 与 115 会员卡的特殊商店冲突：115 要求只售 Shop 稀有度。若这里塞入 1 个先古位，
			// 115 的 FilterSpecialShopInventory 会把它滤掉，剩余 2 个货位 → NMerchantInventory 的
			// 第 3 个空 Relic 子节点 Entry=null，UpdateNavigation 空引用卡死。特殊商店让原版
			// GetDefaultRelicEntries 走（115 的 FillSlot 前缀会把 3 格都强制为 Shop 稀有度）。
			if (RzdiyHex115Rune.IsSpecialShopActive())
			{
				return true;
			}

			__result = BuildMixedShopRelicEntries(player);
			return false;
		}
	}

	// 原版补货（TheCourier 等）走 MerchantRelicEntry.RestockAfterPurchase → FillSlot 的普通稀有度池；
	// 持有本符文时只有“买走的是先古遗物”这一份才从先古池补回先古位（排除当前货架和已持有的）；
	// 普通位补货保持原版随机稀有度混池，保证商店不是只剩先古遗物。
	[HextechPatch("rzdiy-hex063.ancient-shop-restock", "巨型产业", Rune = typeof(RzdiyHex063Rune))]
	[HarmonyPatch(typeof(MerchantRelicEntry), "RestockAfterPurchase", typeof(MerchantInventory))]
	private static class RzdiyHex063AncientRestockPatch
	{
		[HarmonyPrefix]
		private static bool Prefix(MerchantRelicEntry __instance, MerchantInventory? inventory)
		{
			Player player = __instance.Player;
			if (player.GetRelic<RzdiyHex063Rune>() == null
				|| __instance.Model?.Rarity != RelicRarity.Ancient)
			{
				return true;
			}

			RunState runState = (RunState)player.RunState;
			HashSet<string> excluded = inventory == null
				? new HashSet<string>(StringComparer.Ordinal)
				: inventory.RelicEntries
					.Select(static entry => entry.Model)
					.OfType<RelicModel>()
					.Select(static relic => relic.Id.Entry)
					.ToHashSet(StringComparer.Ordinal);
			List<RelicModel> pool = BuildAncientShopPool(player, runState, excluded);
			if (pool.Count == 0)
			{
				return true;
			}

			int index = HextechStableRandom.Index(
				runState,
				pool.Count,
				"rdiy-hex063-restock",
				HextechStableRandom.PlayerKey(player),
				runState.CurrentActIndex.ToString(),
				runState.TotalFloor.ToString());
			MethodInfo? setModel = typeof(MerchantRelicEntry).GetMethod("SetModel", BindingFlags.Instance | BindingFlags.NonPublic);
			if (setModel == null)
			{
				return true;
			}

			setModel.Invoke(__instance, [pool[index]]);
			return false;
		}
	}

	// 不再整店替换：保留原版 [随机稀有度, 随机稀有度, Shop专属] 三格，只把第 1 格换成随机先古遗物。
	// 这样商店既会卖先古遗物，也仍会卖原本的普通/商店遗物（用户：可以出售先古遗物而不是只有先古遗物）。
	private static List<MerchantRelicEntry> BuildMixedShopRelicEntries(Player player)
	{
		RunState runState = (RunState)player.RunState;
		List<RelicModel> pool = BuildAncientShopPool(player, runState, null);
		RelicModel? ancient = null;
		if (pool.Count > 0)
		{
			int index = HextechStableRandom.Index(
				runState,
				pool.Count,
				"rdiy-hex063-shop-ancient",
				HextechStableRandom.PlayerKey(player),
				runState.CurrentActIndex.ToString());
			ancient = pool[index];
		}

		RelicRarity[] rarities =
		[
			RelicFactory.RollRarity(player.PlayerRng.Shops),
			RelicFactory.RollRarity(player.PlayerRng.Shops),
			RelicRarity.Shop
		];
		List<MerchantRelicEntry> entries = new(rarities.Length);
		for (int i = 0; i < rarities.Length; i++)
		{
			entries.Add(i == 0 && ancient != null
				? new MerchantRelicEntry(ancient, player)
				: new MerchantRelicEntry(rarities[i], player));
		}
		return entries;
	}

	// 候选先古遗物池（mutable 实例）。ArchaicTooth / TouchOfOrobas 依赖玩家牌组前置：
	// 与 RelicBundleGrantHelper 同口径先调用 SetupForPlayer，返回 false 的候选剔除。
	private static List<RelicModel> BuildAncientShopPool(Player player, RunState runState, HashSet<string>? excludedIds)
	{
		List<RelicModel> pool = [];
		foreach (RelicModel canonical in ModelDb.AllRelics
			.Where(static relic => relic.Rarity == RelicRarity.Ancient && relic.IsAllowedInShops)
			.OrderBy(static relic => relic.Id.Entry, StringComparer.Ordinal))
		{
			if (!canonical.IsAllowed(runState)
				|| player.Relics.Any(owned => owned.Id == canonical.Id)
				|| (excludedIds != null && excludedIds.Contains(canonical.Id.Entry)))
			{
				continue;
			}

			RelicModel mutable = canonical.ToMutable();
			if (!RzdiyAncientRelicSupport.Prepare(mutable, player, runState))
			{
				continue;
			}

			pool.Add(mutable);
		}

		return pool;
	}
}

/// <summary>获得30点生命上限，现在你在火堆休息时，只能恢复已损生命值的15%</summary>
public sealed partial class RzdiyHex064Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Flash();
		await CreatureCmd.GainMaxHp(Owner.Creature, 30m);
	}

	public override decimal ModifyRestSiteHealAmount(Creature creature, decimal amount)
	{
		if (creature != Owner.Creature)
		{
			return amount;
		}

		decimal missingHp = Math.Max(0m, creature.MaxHp - creature.CurrentHp);
		return Math.Floor(missingHp * 0.15m);
	}
}

/// <summary>你每回合第一次对敌人造成伤害时，使其获得其当前生命值5%的中毒</summary>
public sealed partial class RzdiyHex065Rune : RzdiyHexBatchRune
{
	private bool _triggeredThisTurn;

	protected override bool IsRoleAllowed(Player player) => IsSilentPlayer(player);

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DynamicVar("PoisonPercent", 5m)
	];


	// “每回合第一次对敌人造成伤害时”：按持有者自己的回合计，每回合只触发一次（首次造成未格挡伤害的那名敌人）。
	public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
	{
		if (Owner.Creature.IsDead
			|| target.Side != CombatSide.Enemy
			|| result.UnblockedDamage <= 0
			|| !IsDamageFromOwner(dealer, cardSource))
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
		int poison = FloorToInt(target.CurrentHp * DynamicVars["PoisonPercent"].BaseValue / 100m);
		if (poison <= 0)
		{
			return;
		}

		Flash([target]);
		await PowerCmd.Apply<PoisonPower>(choiceContext, target, poison, Owner.Creature, null);
	}
}



/// <summary>立即获得三组无色牌选牌</summary>
public sealed partial class RzdiyHex066Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Flash();
		List<Reward> rewards = [];
		for (int i = 0; i < 3; i++)
		{
			CardCreationOptions options = CardCreationOptions.ForNonCombatWithDefaultOdds(
				[ModelDb.CardPool<ColorlessCardPool>()]);
			rewards.Add(new CardReward(options, 3, Owner));
		}

		await RewardsCmd.OfferCustom(Owner, rewards);
	}
}

/// <summary>每当你失去生命值时，抽一张牌</summary>
public sealed partial class RzdiyHex067Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => IsIroncladPlayer(player);

	public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
	{
		if (creature != Owner.Creature
			|| delta >= 0m
			|| Owner.Creature.IsDead
			|| Owner.PlayerCombatState == null
			|| Owner.Creature.CombatState == null
			|| !CombatManager.Instance.IsInProgress
			|| CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}

		Flash();
		await CardPileCmd.Draw(new BlockingPlayerChoiceContext(), 1m, Owner, fromHandDraw: false);
	}
}

/// <summary>若你为猎人，移除你毒体系，可以获得储君无色流牌和海克斯；若你为储君，移除你辉星体系，可以获得猎人小刀流牌和海克斯。</summary>
public sealed partial class RzdiyHex068Rune : RzdiyHexBatchRune
{
	// 王卡名单按原版英文卡面文本关键词完整枚举（与卡池成员逐一核对，无遗漏/多列）：
	// - 猎人毒体系：描述含 Poison 的 13 张；猎人小刀流：描述含 Shiv 的 13 张；
	// - 储君辉星体系：描述涉及 Stars 的 16 张；储君无色流：描述含 Colorless 的 6 张。
	private static readonly HashSet<string> SilentPoisonFlowCards = new(StringComparer.Ordinal)
	{
		"ACCELERANT", "BOUNCING_FLASK", "BUBBLE_BUBBLE", "CORROSIVE_WAVE", "CONCOCT", "DEADLY_POISON",
		"ENVENOM", "HAZE", "MIRAGE", "NOXIOUS_FUMES", "OUTBREAK", "POISONED_STAB", "SNAKEBITE"
	};

	private static readonly HashSet<string> RegentColorlessFlowCards = new(StringComparer.Ordinal)
	{
		"BUNDLE_OF_JOY", "HEIRLOOM_HAMMER", "LARGESSE", "MANIFEST_AUTHORITY", "QUASAR", "SPECTRUM_SHIFT"
	};

	private static readonly HashSet<string> RegentStarFlowCards = new(StringComparer.Ordinal)
	{
		"BIG_BANG", "BLACK_HOLE", "CHILD_OF_THE_STARS", "CONVERGENCE", "CRESCENT_SPEAR", "GENESIS",
		"GATHER_LIGHT", "GLOW", "HIDDEN_CACHE", "KNOCKOUT_BLOW", "RADIATE", "ROYAL_GAMBLE",
		"SHINING_STRIKE", "SOLAR_STRIKE", "THE_SEALED_THRONE", "VENERATE",
		// 以下为所有消耗辉星的牌（CanonicalStarCost > 0 或 HasStarCostX，共 23 张，与原 16 张取并集）
		"ALIGNMENT", "ASTRAL_PULSE", "CLOAK_OF_STARS", "COMET", "CONSTELLATION", "DECISIONS_DECISIONS",
		"DEVASTATE", "DYING_STAR", "FALLING_STAR", "GAMMA_BLAST", "GUIDING_STAR", "METEOR_SHOWER",
		"NEUTRON_AEGIS", "PARTICLE_WALL", "QUASAR", "REFLECT", "RESONANCE", "SEVEN_STARS",
		"STARDUST", "THE_SMITH"
	};

	private static readonly HashSet<string> SilentShivFlowCards = new(StringComparer.Ordinal)
	{
		"ACCURACY", "BLADE_DANCE", "BLADE_OF_INK", "BLADE_SYMPHONY", "CLOAK_AND_DAGGER", "FAN_OF_KNIVES",
		"HIDDEN_DAGGERS", "INFINITE_BLADES", "KNIFE_TRAP", "LEADING_STRIKE", "PHANTOM_BLADES",
		"STORM_OF_STEEL", "UP_MY_SLEEVE"
	};

	// 没有统一标签的原版遗物/锻造器：按描述文本里的“中毒”“辉星”枚举（同一关键词口径）。
	private static readonly HashSet<string> PoisonArchetypeRelicTypeNames = new(StringComparer.Ordinal)
	{
		"SneckoSkull", "TwistedFunnel", "VenomForge", "NoxiousFumesForge"
	};

	private static readonly HashSet<string> StarArchetypeRelicTypeNames = new(StringComparer.Ordinal)
	{
		"DivineDestiny", "DivineRight", "GalacticDust", "LunarPastry", "SilverStarsForge", "StarsForge"
	};

	// 180 批符文目前统一注册为 COMPREHENSIVE；对语义上明确属于这四条体系的批次符文补语义名单，和主模组 tagKey 共用。
	private static readonly HashSet<string> PoisonExtraHexTypeNames = new(StringComparer.Ordinal)
	{
		nameof(RzdiyHex065Rune)
	};

	private static readonly HashSet<string> ColorlessExtraHexTypeNames = new(StringComparer.Ordinal)
	{
		nameof(RzdiyHex005Rune), nameof(RzdiyHex066Rune), nameof(RzdiyHex087Rune)
	};

	private static readonly HashSet<string> ShivExtraHexTypeNames = new(StringComparer.Ordinal)
	{
		nameof(NinjutsuTrainingRune), nameof(RzdiyHex105Rune), nameof(RzdiyHex106Rune),
		nameof(RzdiyHex141Rune), nameof(RzdiyHex142Rune), nameof(RzdiyHex143Rune)
	};

	private static MethodInfo? _getPlayerRuneTagKey;

	protected override bool IsRoleAllowed(Player player) => IsRegentPlayer(player) || IsSilentPlayer(player);

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		bool silent = IsSilentPlayer(Owner);
		HashSet<string> ownFlow = silent ? SilentPoisonFlowCards : RegentStarFlowCards;
		List<CardModel> cardsToRemove = Owner.Deck.Cards.Where(card => ownFlow.Contains(card.Id.Entry)).ToList();
		List<RelicModel> relicsToRemove = Owner.Relics
			.Where(relic => !ReferenceEquals(relic, this) && IsOwnArchetypeHolding(relic, silent))
			.ToList();
		if (cardsToRemove.Count == 0 && relicsToRemove.Count == 0)
		{
			return;
		}

		Flash();
		foreach (CardModel card in cardsToRemove)
		{
			await CardPileCmd.RemoveFromDeck(card, showPreview: false);
		}

		// 遗物、锻造器与海克斯一并移除；快照后逐个走原版 RelicCmd.Remove（与 081/083 的移除路径一致）。
		foreach (RelicModel relic in relicsToRemove)
		{
			try
			{
				await RelicCmd.Remove(relic);
			}
			catch (Exception ex)
			{
				HextechLog.Warn("Rzdiy068", $"Failed to remove own-archetype relic {relic.Id.Entry}: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}

	public override CardCreationOptions ModifyCardRewardCreationOptions(Player player, CardCreationOptions options)
	{
		if (player != Owner)
		{
			return options;
		}

		// 敌方潘多拉会在本 hook 之后把 CardPools 换成“除玩家角色外的全部角色池”。
		// 若先套上 068 的过滤器，池替换后只会剩对方体系的少数牌（与稀有度/原池不匹配，出现空奖励或异常选牌）。
		// 因此敌方潘多拉生效时让它的 otherPools 正常接管（其中已含 068 要开放的对方体系牌），不再叠我们的滤镜。
		if (ShouldDeferToEnemyPandorasBox(options))
		{
			return options;
		}

		bool silent = IsSilentPlayer(player);
		HashSet<string> allowed = silent ? RegentColorlessFlowCards : SilentShivFlowCards;
		HashSet<string> ownFlow = silent ? SilentPoisonFlowCards : RegentStarFlowCards;
		CardPoolModel otherPool = silent ? ModelDb.CardPool<RegentCardPool>() : ModelDb.CardPool<SilentCardPool>();
		if (options.CardPools.Contains(otherPool))
		{
			return options;
		}

		HashSet<CardPoolModel> originalPools = options.CardPools.ToHashSet();
		Func<CardModel, bool>? originalFilter = options.CardPoolFilter;
		options.WithCardPools(options.CardPools.Concat([otherPool]).ToList());
		options.WithFilter(card =>
			allowed.Contains(card.Id.Entry)
			|| (originalPools.Contains(card.Pool)
				&& !ownFlow.Contains(card.Id.Entry)
				&& (originalFilter == null || originalFilter(card))));
		return options;
	}

	public override IEnumerable<CardModel> ModifyMerchantCardPool(Player player, IEnumerable<CardModel> options)
	{
		if (player != Owner)
		{
			return options;
		}

		bool silent = IsSilentPlayer(player);
		HashSet<string> allowed = silent ? RegentColorlessFlowCards : SilentShivFlowCards;
		HashSet<string> ownFlow = silent ? SilentPoisonFlowCards : RegentStarFlowCards;
		List<CardModel> list = options.Where(card => !ownFlow.Contains(card.Id.Entry)).ToList();
		HashSet<ModelId> present = list.Select(static card => card.Id).ToHashSet();
		foreach (CardModel canonical in ModelDb.AllCards.Where(card => allowed.Contains(card.Id.Entry)))
		{
			if (present.Add(canonical.Id))
			{
				list.Add(canonical);
			}
		}

		return list;
	}

	private bool ShouldDeferToEnemyPandorasBox(CardCreationOptions options)
	{
		// 与 PandorasBoxEnemyHex.ModifyCardRewardCreationOptions 的生效条件保持一致（不改变非遭遇/禁改池/纯无色奖励）。
		if (options.Source != CardCreationSource.Encounter
			|| options.Flags.HasFlag(CardCreationFlags.NoCardPoolModifications)
			|| options.CardPools.All(static pool => pool.IsColorless))
		{
			return false;
		}

		try
		{
			Type? modifierType = typeof(HextechRelicBase).Assembly.GetType("HextechRunes.HextechMayhemModifier");
			if (modifierType == null)
			{
				return false;
			}

			MethodInfo? findIn = modifierType.GetMethod("FindIn", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			object? modifier = findIn?.Invoke(null, [Owner.RunState]);
			if (modifier == null)
			{
				return false;
			}

			object? active = modifierType.GetMethod("GetActiveMonsterHexes", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.Invoke(modifier, null);
			if (active is System.Collections.IEnumerable hexes)
			{
				foreach (object? kind in hexes)
				{
					if (kind?.ToString() == "PandorasBox")
					{
						HextechLog.Info("Rzdiy068", "Enemy PandorasBox is active; deferring encounter card rewards to its other-character pools.");
						return true;
					}
				}
			}
		}
		catch (Exception ex)
		{
			HextechLog.Warn("Rzdiy068", $"Enemy PandorasBox check failed: {ex.GetType().Name}: {ex.Message}");
		}

		return false;
	}

	private static string? GetPlayerRuneTagKey(RelicModel relic)
	{
		try
		{
			if (_getPlayerRuneTagKey == null)
			{
				Type? catalog = typeof(HextechRelicBase).Assembly.GetType("HextechRunes.HextechCatalog");
				_getPlayerRuneTagKey = catalog?.GetMethod(
					"GetPlayerRuneTagKey",
					BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
					null,
					[typeof(RelicModel)],
					null);
			}

			return _getPlayerRuneTagKey?.Invoke(null, [relic]) as string;
		}
		catch (Exception ex)
		{
			HextechLog.Warn("Rzdiy068", $"Player rune tag lookup failed: {ex.GetType().Name}: {ex.Message}");
			return null;
		}
	}

	private static bool IsOwnArchetypeHolding(RelicModel relic, bool silent)
	{
		string? tag = GetPlayerRuneTagKey(relic);
		string typeName = relic.GetType().Name;
		return silent
			? tag == "POISON" || PoisonExtraHexTypeNames.Contains(typeName) || PoisonArchetypeRelicTypeNames.Contains(typeName)
			: tag == "STARLIGHT" || StarArchetypeRelicTypeNames.Contains(typeName);
	}

	private static bool IsOtherArchetypeHex(RelicModel relic, bool silent)
	{
		string? tag = GetPlayerRuneTagKey(relic);
		string typeName = relic.GetType().Name;
		return silent
			? tag == "COLORLESS" || ColorlessExtraHexTypeNames.Contains(typeName)
			: tag == "SHIV" || ShivExtraHexTypeNames.Contains(typeName);
	}

	// 标签隔离：067 持有者不能再抽到/看到自己体系的海克斯（POISON/STARLIGHT 及 180 语义名单），
	// 但可以抽到对方体系的对应海克斯（无色流/小刀流）；只影响 068 持有者本人，不按海克斯名字硬编码主模组名单。
	[HarmonyPatch]
	[HextechPatch("rzdiy-hex068.archetype-tag-isolation", "创造与匕首", Rune = typeof(RzdiyHex068Rune))]
	private static class ArchetypeTagAvailabilityPatch
	{
		[HarmonyTargetMethod]
		private static MethodBase? TargetMethod()
		{
			Type? catalog = typeof(HextechRelicBase).Assembly.GetType("HextechRunes.HextechCatalog");
			return catalog?.GetMethod(
				"IsAvailableForPlayer",
				BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
				null,
				[typeof(RelicModel), typeof(Player)],
				null);
		}

		[HarmonyPostfix]
		private static void Postfix(RelicModel relic, Player player, ref bool __result)
		{
			try
			{
				if (player.GetRelic<RzdiyHex068Rune>() == null)
				{
					return;
				}

				bool silent = player.Character.Id == ModelDb.GetId<Silent>();
				if (silent)
				{
					if (IsOwnArchetypeHolding(relic, true))
					{
						__result = false;
					}
					else if (IsOtherArchetypeHex(relic, true)
						&& (!RzdiyHexCrossCharacterSupport.IsMultiplayerOnlyType(relic.GetType()) || HextechRelicBase.IsNetworkMultiplayerRun()))
					{
						__result = true;
					}
				}
				else if (player.Character.Id == ModelDb.GetId<Regent>())
				{
					if (IsOwnArchetypeHolding(relic, false))
					{
						__result = false;
					}
					else if (IsOtherArchetypeHex(relic, false)
						&& (!RzdiyHexCrossCharacterSupport.IsMultiplayerOnlyType(relic.GetType()) || HextechRelicBase.IsNetworkMultiplayerRun()))
					{
						__result = true;
					}
				}
			}
			catch (Exception ex)
			{
				HextechLog.Warn("Rzdiy068", $"Archetype availability isolation failed: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}
}

/// <summary>每幕将随机标记7处敌人，胜利后将获得200金币。</summary>
public sealed partial class RzdiyHex069Rune : RzdiyHexBatchRune
{
	private const int MarkCount = 7;
	private const int VictoryGold = 200;

	// 2026-12-22 round123：存档已领悬赏坐标。Quest 不进 SerializableMapPoint → 读档后
	// AfterMapGenerated 会把本幕 7 个标记重新加上（已领的也会复活星标）；改存 act+已领坐标，
	// 仅保留未领悬赏标记，并清掉跨层/抄来的旧标签。
	// round156 同 025：int 默认值是 0，-1 是属性初始值。SaveIfNotTypeDefault 会漏掉 ActIndex=0；
	// 改用 SaveIfNotPropertyDefault，0 也进入序列化，避免两端保存字段状态不同步。
	[SavedProperty(SerializationCondition.SaveIfNotPropertyDefault)]
	public int SavedBountyActIndex { get; set; } = -1;

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	private int[] SavedBountyClaimedCols { get; set; } = Array.Empty<int>();

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	private int[] SavedBountyClaimedRows { get; set; } = Array.Empty<int>();

	protected override bool IsRoleAllowed(Player player) => true;

	public override Task AfterObtained()
	{
		MarkCurrentActEnemies(Owner, Owner.RunState.CurrentActIndex, Owner.RunState.Map);
		return Task.CompletedTask;
	}

	public override Task AfterMapGenerated(ActMap map, int actIndex)
	{
		// 必须用回调传入的最终 map：GenerateMap 要等本回调结束后才把 State.Map 换成新图；
		// 旧写法读 runState.Map 会一直标到上一幕的旧图，导致悬赏令只有第一幕生效。
		// 此回调在 ModifyGeneratedMap / ModifyGeneratedMapLate（含藏宝图 SpoilsActMap 替换）之后，
		// 所以藏宝图、稀世珍宝、极速追杀、探索者、062/115 改完的新图都按最终节点标记。
		MarkCurrentActEnemies(Owner, actIndex, map);
		return Task.CompletedTask;
	}

	private void ResetClaimedForAct(int actIndex)
	{
		if (SavedBountyActIndex == actIndex) return;
		SavedBountyActIndex = actIndex;
		SavedBountyClaimedCols = Array.Empty<int>();
		SavedBountyClaimedRows = Array.Empty<int>();
	}

	private bool HasBountyClaimed(MapCoord coord)
	{
		int n = Math.Min(SavedBountyClaimedCols.Length, SavedBountyClaimedRows.Length);
		for (int i = 0; i < n; i++)
		{
			if (SavedBountyClaimedCols[i] == coord.col && SavedBountyClaimedRows[i] == coord.row) return true;
		}
		return false;
	}

	private void MarkBountyClaimed(MapCoord coord)
	{
		if (HasBountyClaimed(coord)) return;
		List<int> cols = [.. SavedBountyClaimedCols];
		List<int> rows = [.. SavedBountyClaimedRows];
		cols.Add(coord.col);
		rows.Add(coord.row);
		SavedBountyClaimedCols = cols.ToArray();
		SavedBountyClaimedRows = rows.ToArray();
	}

	private static void MarkCurrentActEnemies(Player owner, int actIndex, ActMap? map)
	{
		if (map == null)
		{
			return;
		}

		RunState runState = (RunState)owner.RunState;

		List<RzdiyHex069Rune> holders = runState.Players
			.Select(static player => player.GetRelic<RzdiyHex069Rune>())
			.OfType<RzdiyHex069Rune>()
			.ToList();
		if (holders.Count == 0)
		{
			return;
		}

		foreach (RzdiyHex069Rune holder in holders) holder.ResetClaimedForAct(actIndex);

		List<MapPoint> pool = map.GetAllMapPoints()
			.Where(static point => point.PointType is MapPointType.Monster or MapPointType.Elite)
			.OrderBy(static point => point.coord.row)
			.ThenBy(static point => point.coord.col)
			.ToList();
		if (pool.Count == 0)
		{
			return;
		}

		int count = Math.Min(MarkCount, pool.Count);
		List<MapPoint> chosen = [];
		for (int i = 0; i < count; i++)
		{
			int index = HextechStableRandom.IndexFromRawParts(
				pool.Count,
				runState.Rng.StringSeed,
				"rdiy-hex069-mark",
				actIndex.ToString(),
				i.ToString());
			MapPoint point = pool[index];
			pool.RemoveAt(index);
			chosen.Add(point);
		}

		// 清掉本图上的旧 RzdiyHex069Rune 标签（跨层抄来的/上一次刷新带来的），只重建本幕未领的 7 个标记。
		foreach (MapPoint point in map.GetAllMapPoints())
		{
			foreach (RzdiyHex069Rune stale in point.Quests.OfType<RzdiyHex069Rune>().ToList())
			{
				point.RemoveQuest(stale);
			}
		}

		foreach (RzdiyHex069Rune holder in holders)
		{
			foreach (MapPoint point in chosen)
			{
				if (holder.HasBountyClaimed(point.coord)) continue;
				if (!point.Quests.Contains(holder)) point.AddQuest(holder);
			}
		}
	}

	public override async Task AfterCombatVictory(CombatRoom room)
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		MapPoint? point = Owner.RunState.CurrentMapPoint;
		if (point == null || !point.Quests.Contains(this))
		{
			return;
		}

		// 只认实际 Monster/Elite 节点（防止标记被其它改图留在了别的房间）；旧/跨层标签直接摘掉，不给钱。
		if (point.PointType is not (MapPointType.Monster or MapPointType.Elite))
		{
			point.RemoveQuest(this);
			return;
		}

		point.RemoveQuest(this);
		ResetClaimedForAct(Owner.RunState.CurrentActIndex);
		MarkBountyClaimed(point.coord);
		Flash();
		await PlayerCmd.GainGold(VictoryGold, Owner);
	}
}

public sealed partial class RzdiyHex070Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	// “失去生命”按无格挡、无增伤修正的伤害处理（不触发格挡/力量/易伤），只扣20点生命。
	public override async Task BeforeCombatStart()
	{
		if (Owner.Creature.IsDead
			|| Owner.Creature.CombatState is not HextechCombatState combatState
			|| CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}

		List<Creature> enemies = combatState.Enemies.Where(static e => !e.IsDead).ToList();
		if (enemies.Count == 0)
		{
			return;
		}

		Flash();
		await HextechGameApiCompat.Damage(
			new BlockingPlayerChoiceContext(),
			enemies,
			20m,
			ValueProp.Unblockable | ValueProp.Unpowered,
			null,
			null);
	}
}

/// <summary>为你的所有打击附魔:伶俐6（仅当牌组存在可附魔打击时才会出现）</summary>
public sealed partial class RzdiyHex071Rune : RzdiyHexBatchRune
{
	private const int EnchantAmount = 6;

	// 2026-12-22 round129：没有打击，或所有打击都已附魔/不可附魔（没有可接受伶俐的打击）时，本海克斯不出现在选择池。
	// 条件与 AfterObtained 的候选判定共用 CanEnchantStrike，避免“会出现但拿到没效果”。
	protected override bool IsRoleAllowed(Player player)
		=> player.RunState.CurrentActIndex < 2 && HasEnchantableStrike(player);

	internal static bool HasEnchantableStrike(Player player)
	{
		EnchantmentModel canonical = ModelDb.Enchantment<Adroit>();
		return player.Deck.Cards.Any(card => CanEnchantStrike(card, canonical));
	}

	private static bool CanEnchantStrike(CardModel card, EnchantmentModel canonical)
		=> card.Tags.Contains(CardTag.Strike) && card.Enchantment == null && canonical.CanEnchant(card);

	public override bool HasUponPickupEffect => true;

	// “打击”按原版 CardTag.Strike 判定（含剑柄打击等所有打击类牌）。
	public override Task AfterObtained()
	{
		EnchantmentModel canonical = ModelDb.Enchantment<Adroit>();
		bool changed = false;
		foreach (CardModel card in Owner.Deck.Cards.ToList())
		{
			if (!CanEnchantStrike(card, canonical))
			{
				continue;
			}

			CardCmd.Enchant<Adroit>(card, EnchantAmount);
			changed = true;
		}

		if (changed)
		{
			Flash();
		}

		return Task.CompletedTask;
	}
}

/// <summary>位于火堆节点时，你可以选择向左右移动</summary>
public sealed partial class RzdiyHex072Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	// 本体没有“局部可走点”的模型 Hook；MapTravel.GetTravelablePointsFrom 决定地图上可点的节点。
	// 位于火堆节点时，把同一行中尚未访问过的其它节点加入可走点（向左右横移）。
	// 横移后 VisitedMapCoords 会有同层两个坐标；对应地，AppendToMapPointHistory 追加的同层旧记录会被移除，
	// 使 MapPointHistory 仍按 row 一一对应，不破坏 GetHistoryEntryFor 等按 row 索引的读法。
	[HextechPatch("rzdiy-hex072.sideways-travel", "联谊之火", Rune = typeof(RzdiyHex072Rune))]
	[HarmonyPatch(typeof(MapTravel), nameof(MapTravel.GetTravelablePointsFrom))]
	private static class RzdiyHex072TravelPatch
	{
		[HarmonyPostfix]
		private static void Postfix(IRunState runState, MapPoint currentPoint, ref IEnumerable<MapPoint> __result)
		{
			// 仅本地玩家（持有者）可看到/选择同层横移候选；其他玩家仍只有原版可走点。
			// 多人投票后由原版 MapSelectionSynchronizer 在票中随机选路线。
			Player? localPlayer = MegaCrit.Sts2.Core.Context.LocalContext.GetMe(runState);
			if (currentPoint.PointType != MapPointType.RestSite
				|| localPlayer?.GetRelic<RzdiyHex072Rune>() == null)
			{
				return;
			}

			List<MapPoint> sideways = runState.Map.GetPointsInRow(currentPoint.coord.row)
				.Where(point => point.coord.col != currentPoint.coord.col)
				.Where(point => !runState.VisitedMapCoords.Contains(point.coord))
				.ToList();
			if (sideways.Count > 0)
			{
				__result = __result.Concat(sideways).ToList();
			}
		}
	}

	[HextechPatch("rzdiy-hex072.sideways-history", "联谊之火", Rune = typeof(RzdiyHex072Rune))]
	[HarmonyPatch(typeof(RunState), nameof(RunState.AppendToMapPointHistory))]
	private static class RzdiyHex072HistoryPatch
	{
		[HarmonyPostfix]
		private static void Postfix(RunState __instance)
		{
			IReadOnlyList<MapCoord> visited = __instance.VisitedMapCoords;
			if (visited.Count < 2 || visited[^2].row != visited[^1].row)
			{
				return;
			}

			int actIndex = __instance.CurrentActIndex;
			if (actIndex < 0 || actIndex >= __instance.MapPointHistory.Count)
			{
				return;
			}

			int row = visited[^1].row;
			if (__instance.MapPointHistory[actIndex] is List<MapPointHistoryEntry> history && history.Count > row + 1)
			{
				// 刚追加的是同层第二个节点：删掉同层旧记录（索引 row），后一条前移回 row，历史仍与行号一一对应。
				history.RemoveAt(row);
			}
		}
	}
}

/// <summary>位于火堆节点时，你下一步行动可以无视当前的路线</summary>
public sealed partial class RzdiyHex073Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	// 原版 MapTravel 在 ShouldAllowFreeTravel() 为 true 时放行下一整行的所有节点（不要求是当前节点的子节点）。
	public override bool ShouldAllowFreeTravel()
	{
		// 只对本地持有者放行：多人时各客户端各自计算可走点（非持有者仍受原版路径限制）；
		// 各人投票后由原版 MapSelectionSynchronizer 在票中随机选路线。
		return MegaCrit.Sts2.Core.Context.LocalContext.IsMe(Owner)
			&& Owner.RunState.CurrentMapPoint?.PointType == MapPointType.RestSite;
	}
}

// 核心充能（060）的临时力量/敏捷：继承原版临时 Power 基类，OriginModel 指向 060 符文，以获得正确标题/悬浮提示/回合末回收。
public sealed class RzdiyHex060TemporaryStrengthPower : TemporaryStrengthPower
{
	public override AbstractModel OriginModel => ModelDb.Relic<RzdiyHex060Rune>();
}

public sealed class RzdiyHex060TemporaryDexterityPower : TemporaryDexterityPower
{
	public override AbstractModel OriginModel => ModelDb.Relic<RzdiyHex060Rune>();
}

/// <summary>062/063 的“所有遗物”候选池前置：先古遗物里 ArchaicTooth / TouchOfOrobas / DustyTome 需要玩家相关前置。</summary>
internal static class RzdiyAncientRelicSupport
{
	internal static bool Prepare(RelicModel candidate, Player player, RunState runState)
	{
		switch (candidate)
		{
			case ArchaicTooth tooth:
				return tooth.SetupForPlayer(player);
			case TouchOfOrobas touch:
				return touch.SetupForPlayer(player);
			case DustyTome tome:
				if (tome.AncientCard == null)
				{
					PrepareDustyTome(tome, player, runState);
				}

				return tome.AncientCard != null;
			default:
				return true;
		}
	}

	// DustyTome.SetupForPlayer 用 PlayerRng.Rewards 随机抽牌，会推进共享随机；这里改用稳定随机预先设定它的先古牌。
	private static void PrepareDustyTome(DustyTome tome, Player player, RunState runState)
	{
		List<CardModel> cards = player.Character.CardPool
			.GetUnlockedCards(player.UnlockState, player.RunState.CardMultiplayerConstraint)
			.Where(static card => card.Rarity == CardRarity.Ancient)
			.Where(static card => ArchaicTooth.TranscendenceCards.All(transcendence => transcendence.Id != card.Id))
			.ToList();
		if (cards.Count == 0)
		{
			return;
		}

		int index = HextechStableRandom.Index(
			runState,
			cards.Count,
			"rdiy-dusty-tome",
			HextechStableRandom.PlayerKey(player),
			runState.CurrentActIndex.ToString());
		tome.AncientCard = cards[index].Id;
	}
}
