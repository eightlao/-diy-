using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Saves;

namespace HextechRunes;

/// <summary>位于火堆节点时，你可以选择向后移动一步到未经过的节点</summary>
public sealed partial class RzdiyHex074Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	// 原版 NMapScreen.RecalculateTravelability 通过 MapTravel.GetTravelablePointsFrom 计算可点节点。
	// 火堆节点上把上一行「未经过」的节点并入可移动集合；地图打开时即可直接点选回退。
	// 多人共享地图的票选语义沿用原版：任一人持有该符文即对全队开放这些节点。
	[HarmonyPatch(typeof(MapTravel), nameof(MapTravel.GetTravelablePointsFrom))]
	[HextechPatch("rzdiy-hex074.rest-site-backtrack", "回溯之火", Rune = typeof(RzdiyHex074Rune))]
	private static class RestSiteBacktrackPatch
	{
		[HarmonyPostfix]
		private static void Postfix(IRunState runState, MapPoint currentPoint, ref IEnumerable<MapPoint> __result)
		{
			try
			{
				// 仅本地玩家（持有者）看到额外回溯候选；多人投票时各人只看到自己的可走点，
				// 最后由原版 MapSelectionSynchronizer 在所有票中随机选路线（原版语义）。
				Player? localPlayer = MegaCrit.Sts2.Core.Context.LocalContext.GetMe(runState);
				if (currentPoint.PointType != MapPointType.RestSite
					|| currentPoint.coord.row <= 0
					|| localPlayer?.GetRelic<RzdiyHex074Rune>() == null)
				{
					return;
				}

				HashSet<MapCoord> visited = runState.VisitedMapCoords.ToHashSet();
				List<MapPoint> extra = runState.Map.GetPointsInRow(currentPoint.coord.row - 1)
					.Where(point => !visited.Contains(point.coord))
					.ToList();
				if (extra.Count == 0)
				{
					return;
				}

				__result = __result.Concat(extra).Distinct().ToList();
			}
			catch (Exception ex)
			{
				HextechLog.Warn("Rzdiy074", $"Rest-site backtrack map patch failed: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}
}

/// <summary>你的腐化/幽魂形态/偏差认知可在金卡中出现，本层Boss战结束时，这张卡会额外出现在奖励卡牌中</summary>
public sealed partial class RzdiyHex075Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Corruption>(),
		HoverTipFactory.FromCard<WraithForm>(),
		HoverTipFactory.FromCard<BiasedCognition>()
	];
	protected override bool IsRoleAllowed(Player player) => IsIroncladPlayer(player) || IsSilentPlayer(player) || IsDefectPlayer(player);

	// 金卡=稀有卡奖励选项。选项池里已有稀有卡时，把本角色的先古稀有度牌作为额外选项加入；
	// 本层 Boss 战后用原版 SpecialCardReward 再把这张牌额外塞进奖励列表。
	private CardModel? GetAncientCard(Player player)
	{
		if (IsIroncladPlayer(player)) return ModelDb.Card<Corruption>();
		if (IsSilentPlayer(player)) return ModelDb.Card<WraithForm>();
		if (IsDefectPlayer(player)) return ModelDb.Card<BiasedCognition>();
		return null;
	}

	public override bool TryModifyCardRewardOptions(Player player, List<CardCreationResult> cardRewardOptions, CardCreationOptions creationOptions)
	{
		if (player != Owner
			|| cardRewardOptions.Count == 0
			|| creationOptions.Source != CardCreationSource.Encounter)
		{
			return false;
		}

		if (!cardRewardOptions.Any(static option => option.Card.Rarity == CardRarity.Rare))
		{
			return false;
		}

		CardModel? ancient = GetAncientCard(player);
		if (ancient == null || cardRewardOptions.Any(option => option.Card.Id == ancient.Id))
		{
			return false;
		}

		cardRewardOptions.Add(new CardCreationResult(Owner.RunState.CreateCard(ancient, Owner)));
		Flash();
		return true;
	}

	public override Task AfterCombatVictory(CombatRoom room)
	{
		if (Owner.Creature.IsDead || room.RoomType != RoomType.Boss)
		{
			return Task.CompletedTask;
		}

		CardModel? ancient = GetAncientCard(Owner);
		if (ancient == null)
		{
			return Task.CompletedTask;
		}

		room.AddExtraReward(Owner, new SpecialCardReward(Owner.RunState.CreateCard(ancient, Owner), Owner));
		Flash();
		return Task.CompletedTask;
	}

	private string? GetCharacterDescriptionKey(Player player)
	{
		if (IsIroncladPlayer(player)) return "RZDIY_HEX075_RUNE.description_ironclad";
		if (IsSilentPlayer(player)) return "RZDIY_HEX075_RUNE.description_silent";
		if (IsDefectPlayer(player)) return "RZDIY_HEX075_RUNE.description_defect";
		return null;
	}

	// 原初回归按角色显示各自的文本（三个角色的三种腐化/幽魂形态/偏差认知）。
	// 选择界面里候选遗物的 Owner 为空，因此先用 Owner，没 Owner 再取本地玩家。
	[HarmonyPatch(typeof(RelicModel), nameof(RelicModel.DynamicDescription), MethodType.Getter)]
	[HextechPatch("rzdiy-hex075.per-character-description", "原初回归", Rune = typeof(RzdiyHex075Rune))]
	private static class PerCharacterDescriptionPatch
	{
		[HarmonyPostfix]
		private static void Postfix(RelicModel __instance, ref LocString __result)
		{
			try
			{
				if (__instance is not RzdiyHex075Rune rune)
				{
					return;
				}

				// 图鉴/候选池会读 canonical 的 DynamicDescription；canonical 的 Owner getter 必抛 CanonicalModelException，必须先判 IsCanonical。
				Player? viewer = __instance.IsCanonical ? null : __instance.Owner;
				if (viewer == null)
				{
					viewer = MegaCrit.Sts2.Core.Context.LocalContext.GetMe(
						MegaCrit.Sts2.Core.Runs.RunManager.Instance?.DebugOnlyGetState()?.Players);
				}

				string? key = viewer == null ? null : rune.GetCharacterDescriptionKey(viewer);
				if (key != null && LocString.Exists("relics", key))
				{
					__result = new LocString("relics", key);
				}
			}
			catch (Exception ex)
			{
				HextechLog.Warn("Rzdiy075", $"Per-character description patch failed: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}
}

/// <summary>每进入新的房间时，若你的金币小于400，则将你的金币补充至400</summary>
public sealed partial class RzdiyHex076Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	private const int GoldFloor = 400;

	public override async Task AfterRoomEntered(AbstractRoom room)
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		int missing = GoldFloor - Owner.Gold;
		if (missing <= 0)
		{
			return;
		}

		Flash();
		await PlayerCmd.GainGold(missing, Owner);
	}
}

/// <summary>每经过一层，获得等同于当前金币12%的金币</summary>
public sealed partial class RzdiyHex077Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task AfterRoomEntered(AbstractRoom room)
	{
		if (Owner.Creature.IsDead || Owner.Gold <= 0)
		{
			return;
		}

		int gain = FloorToInt(Owner.Gold * 0.12m);
		if (gain <= 0)
		{
			return;
		}

		Flash();
		await PlayerCmd.GainGold(gain, Owner);
	}
}

/// <summary>获得等同于当前金币数100%的金币</summary>
public sealed partial class RzdiyHex078Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		if (Owner.Creature.IsDead || Owner.Gold <= 0)
		{
			return;
		}

		int gain = Owner.Gold;
		Flash();
		await PlayerCmd.GainGold(gain, Owner);
	}
}

/// <summary>当你在休息处锻造卡牌时，可以额外升级一张卡牌</summary>
public sealed partial class RzdiyHex079Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	private bool _selectingExtraUpgrade;

	public override async Task AfterRestSiteSmith(Player player)
	{
		if (player != Owner || Owner.Creature.IsDead || _selectingExtraUpgrade)
		{
			return;
		}

		_selectingExtraUpgrade = true;
		try
		{
			CardSelectorPrefs prefs = new(CardSelectorPrefs.UpgradeSelectionPrompt, 1)
			{
				Cancelable = true,
				RequireManualConfirmation = true
			};
			IEnumerable<CardModel> selected = await CardSelectCmd.FromDeckForUpgrade(Owner, prefs);
			foreach (CardModel card in selected)
			{
				Flash();
				CardCmd.Upgrade(card);
			}
		}
		finally
		{
			_selectingExtraUpgrade = false;
		}
	}
}

/// <summary>你不会再被施加虚弱和易伤</summary>
public sealed partial class RzdiyHex080Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override bool TryModifyPowerAmountReceived(PowerModel canonicalPower, Creature target, decimal amount, Creature? applier, out decimal modifiedAmount)
	{
		modifiedAmount = amount;
		if (target != Owner.Creature
			|| amount <= 0m
			|| (canonicalPower is not WeakPower && canonicalPower is not VulnerablePower))
		{
			return false;
		}

		modifiedAmount = 0m;
		return true;
	}

	public override Task AfterModifyingPowerAmountReceived(PowerModel power)
	{
		if (power is WeakPower or VulnerablePower)
		{
			Flash([Owner.Creature]);
		}

		return Task.CompletedTask;
	}
}

/// <summary>你现在可以获得其他角色的专属海克斯，立即随机获得一个同品级其他角色专属的海克斯</summary>
public sealed partial class RzdiyHex081Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		Flash();
		List<Type> candidates = RzdiyHexCrossCharacterSupport.GetOtherCharacterExclusiveTypes(Owner, HextechRarityTier.Silver);
		await RzdiyHexCrossCharacterSupport.ObtainRandomRunes(Owner, candidates, 1, "rzdiy-hex081");
	}

	// 「你现在可以获得其他角色的专属海克斯」：把 HextechRunes 的统一可用性入口 IsAvailableForPlayer
	// 在玩家持有 081/082/083 时，对其他角色专属符文放行。该入口是内部静态方法，只能动态解析补丁。
	// 边界：以 metadata 的 characterPool 或本批次「IsRoleAllowed 为唯一条件」的符文判定角色专属；
	// 其它非角色限制（例如牌组条件）不会被误放开。
	[HarmonyPatch]
	[HextechPatch("rzdiy.cross-character.availability", "棱镜碎片/棱光残块/多彩结晶", Runes = [typeof(RzdiyHex081Rune), typeof(RzdiyHex082Rune), typeof(RzdiyHex083Rune)])]
	private static class CrossCharacterAvailabilityPatch
	{
		[HarmonyTargetMethod]
		private static MethodBase? TargetMethod()
		{
			Type? catalog = typeof(HextechRelicBase).Assembly.GetType("HextechRunes.HextechCatalog");
			return catalog?.GetMethod("IsAvailableForPlayer", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, [typeof(RelicModel), typeof(Player)], null);
		}

		[HarmonyPostfix]
		private static void Postfix(RelicModel relic, Player player, ref bool __result)
		{
			try
			{
				if (__result || !RzdiyHexCrossCharacterSupport.HasUnlock(player))
				{
					return;
				}

				if (RzdiyHexCrossCharacterSupport.IsOtherCharacterExclusiveType(relic.GetType(), player))
				{
					__result = true;
				}
			}
			catch (Exception ex)
			{
				HextechLog.Warn("RzdiyCrossCharacter", $"Availability postfix failed: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}
}

/// <summary>你现在可以获得其他角色的专属海克斯，进行两次同品级（金）其他角色专属的海克斯二选一</summary>
public sealed partial class RzdiyHex082Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	// 2026-12-22 round132：由「立即随机获得 2 个」改为「两次同品级其他角色专属海克斯二选一」。
	// 每次从当前可用的金品级其他角色专属海克斯里，用稳定随机抽 2 个作二选一；选 1 个 Obtained 后，
	// 第二次候选会经 GetOtherCharacterExclusiveTypes 自动排除已拥有——保证两轮不会重复、仍同品级。
	public override async Task AfterObtained()
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		Flash();
		for (int round = 0; round < 2; round++)
		{
			if (Owner.Creature.IsDead)
			{
				break;
			}

			List<Type> candidates = RzdiyHexCrossCharacterSupport.GetOtherCharacterExclusiveTypes(Owner, HextechRarityTier.Gold);
			if (candidates.Count == 0)
			{
				break;
			}

			List<Type> picked = HextechStableRandom.PickDistinct(
				candidates,
				Math.Min(2, candidates.Count),
				(RunState)Owner.RunState,
				static type => ModelDb.GetId(type).Entry,
				"rzdiy-hex082-options",
				HextechStableRandom.PlayerKey(Owner),
				round.ToString());
			List<RelicModel> options = picked.Select(static type => ModelDb.GetById<RelicModel>(ModelDb.GetId(type)).ToMutable()).ToList();
			if (options.Count == 0)
			{
				break;
			}

			RelicModel? selected = await HextechRunesApi.SelectRelicOption(Owner, options, "rzdiy-hex082-selection-" + round);
			if (selected == null)
			{
				continue;
			}

			RelicModel toObtain = selected.IsCanonical ? selected.ToMutable() : selected;
			await RelicCmd.Obtain(toObtain, Owner);
		}
	}
}

/// <summary>你现在可以获得其他角色的专属海克斯，立即进行三次随机品阶的海克斯选择</summary>
public sealed partial class RzdiyHex083Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		Flash();
		HextechRarityTier[] rarities = Enum.GetValues<HextechRarityTier>();
		for (int i = 0; i < 3; i++)
		{
			if (Owner.Creature.IsDead)
			{
				break;
			}

			HextechRarityTier rarity = rarities[HextechStableRandom.Index(
				(RunState)Owner.RunState,
				rarities.Length,
				"rzdiy-hex083-rarity",
				HextechStableRandom.PlayerKey(Owner),
				i.ToString())];
			List<RelicModel> options = RzdiyHexCrossCharacterSupport.BuildSelectionOptions(Owner, rarity);
			if (options.Count == 0)
			{
				continue;
			}

			RelicModel? selected = await HextechRunesApi.SelectRelicOption(Owner, options, "rzdiy-hex083-selection-" + i);
			if (selected == null)
			{
				continue;
			}

			RelicModel toObtain = selected.IsCanonical ? selected.ToMutable() : selected;
			await RelicCmd.Obtain(toObtain, Owner);
		}
	}
}

/// <summary>你每消耗一张碎屑，往你的手牌里添加一张迫降或者碰撞轨迹，回合结束时，将一张碎屑加入抽牌堆</summary>
public sealed partial class RzdiyHex084Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<CrashLanding>(),
		HoverTipFactory.FromCard<CollisionCourse>(),
		HoverTipFactory.FromCard<Debris>()
	];
	protected override bool IsRoleAllowed(Player player) => IsRegentPlayer(player);

	private int _exhaustOrdinal;

	public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
	{
		if (card.Owner != Owner
			|| card is not Debris
			|| Owner.Creature.IsDead
			|| Owner.Creature.CombatState is not HextechCombatState combatState
			|| CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}

		int ordinal = _exhaustOrdinal++;
		bool useCrashLanding = HextechStableRandom.Index(
			(RunState)Owner.RunState,
			2,
			"rzdiy-hex084-debris-reward",
			HextechStableRandom.PlayerKey(Owner),
			ordinal.ToString()) == 0;
		CardModel generated = useCrashLanding
			? combatState.CreateCard<CrashLanding>(Owner)
			: combatState.CreateCard<CollisionCourse>(Owner);
		Flash();
		await HextechCardGeneration.AddGeneratedCardToCombat(generated, PileType.Hand, addedByPlayer: true);
	}

	public override async Task BeforeTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side != Owner.Creature.Side
			|| Owner.Creature.IsDead
			|| Owner.Creature.CombatState is not HextechCombatState combatState)
		{
			return;
		}

		CardModel debris = combatState.CreateCard<Debris>(Owner);
		Flash();
		await HextechCardGeneration.AddGeneratedCardToCombat(debris, PileType.Draw, addedByPlayer: true, previewNonHandAdds: false);
	}
}

/// <summary>获得一张发掘</summary>
public sealed partial class RzdiyHex085Rune : RzdiyHexBatchRune
{
	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<RzdiyHex085Card>()
	];

	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	// 原版没有名为「发掘」的牌：用本组新建的 RzdiyHex085Card（塔一铁甲战士稀有技能 Exhume 一比一复刻，卡图 sts1_exhume_art.png）
	// 放入牌组。该卡由 lead 注册进 TokenCardPool 并补 RZDIY_HEX085_CARD.* 本地化。
	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<RzdiyHex085Card>(1);
	}
}

/// <summary>回合开始时，获得两层覆甲并失去一点力量</summary>
public sealed partial class RzdiyHex086Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => IsNecrobinderPlayer(player);

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner || Owner.Creature.IsDead || Owner.Creature.CombatState == null)
		{
			return;
		}

		Flash();
		await PowerCmd.Apply<PlatingPower>(choiceContext, Owner.Creature, 2m, Owner.Creature, null);
		await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, -1m, Owner.Creature, null);
	}
}

/// <summary>从牌组中移除2张牌，随机获得2张无色牌</summary>
public sealed partial class RzdiyHex087Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	private const int RemoveCount = 2;
	private const int ColorlessCount = 2;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		CardSelectorPrefs prefs = new(CardSelectorPrefs.RemoveSelectionPrompt, RemoveCount);
		List<CardModel> removed = (await CardSelectCmd.FromDeckForRemoval(Owner, prefs)).ToList();
		if (removed.Count > 0)
		{
			Flash();
			foreach (CardModel card in removed)
			{
				await CardPileCmd.RemoveFromDeck(card);
			}
		}

		await GrantRandomColorlessCards(ColorlessCount);
	}

	private async Task GrantRandomColorlessCards(int count)
	{
		List<CardModel> pool = ModelDb.CardPool<ColorlessCardPool>()
			.GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint)
			.Where(static card => card.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare)
			.Where(static card => card.CanBeGeneratedByModifiers)
			.DistinctBy(static card => card.Id)
			.OrderBy(static card => card.Id.Entry, StringComparer.Ordinal)
			.ToList();
		if (pool.Count == 0)
		{
			return;
		}

		List<CardModel> picked = HextechStableRandom.PickDistinct(
			pool,
			count,
			(RunState)Owner.RunState,
			HextechStableRandom.CardKey,
			"rzdiy-hex087-colorless",
			HextechStableRandom.PlayerKey(Owner));
		List<CardPileAddResult> results = [];
		foreach (CardModel canonical in picked)
		{
			CardModel card = Owner.RunState.CreateCard(canonical, Owner);
			results.Add(await CardPileCmd.Add(card, PileType.Deck));
			SaveManager.Instance.MarkCardAsSeen(card);
		}

		if (results.Count > 0)
		{
			CardCmd.PreviewCardPileAdd(results, 2f);
		}
	}
}

/// <summary>每当奥斯提死亡时，获得2最大生命值</summary>
public sealed partial class RzdiyHex088Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => IsNecrobinderPlayer(player);

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new MaxHpVar(2m)
	];

#if STS2_113_OR_NEWER
	public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature target, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
#else
	public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature target, bool wasRemovalPrevented, float deathAnimLength)
#endif
	{
		if (wasRemovalPrevented
			|| Owner.Creature.IsDead
			|| target.PetOwner != Owner
			|| target.Monster is not Osty)
		{
			return Task.CompletedTask;
		}

		Flash();
		return CreatureCmd.GainMaxHp(Owner.Creature, DynamicVars.MaxHp.BaseValue);
	}
}

/// <summary>商人售卖的普通稀有度货物价格减少80%，并且在售卖后会立即补货</summary>
public sealed partial class RzdiyHex089Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	private const decimal DiscountMultiplier = 0.2m;

	public override decimal ModifyMerchantPrice(Player player, MerchantEntry entry, decimal cost)
	{
		if (player != Owner || !IsCommonRarityGoods(entry))
		{
			return cost;
		}

		return cost * DiscountMultiplier;
	}

	public override bool ShouldRefillMerchantEntry(MerchantEntry entry, Player player)
	{
		return player == Owner && IsCommonRarityGoods(entry);
	}

	private static bool IsCommonRarityGoods(MerchantEntry entry)
	{
		return entry switch
		{
			MerchantCardEntry card => card.CreationResult?.Card.Rarity == CardRarity.Common,
			MerchantRelicEntry relic => relic.Model?.Rarity == RelicRarity.Common,
			MerchantPotionEntry potion => potion.Model?.Rarity == PotionRarity.Common,
			_ => false
		};
	}
}

/// <summary>你的启动流程额外会使你抽四张牌，获得三点能量，恢复两点生命，获得一点集中，拾起时将一张启动流程加入牌组</summary>
public sealed partial class RzdiyHex090Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<BootSequence>()
	];
	protected override bool IsRoleAllowed(Player player) => IsDefectPlayer(player);

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<BootSequence>(1);
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Card is not BootSequence
			|| cardPlay.Card.Owner != Owner
			|| Owner.Creature.IsDead
			|| Owner.Creature.CombatState == null)
		{
			return;
		}

		Flash();
		await CardPileCmd.Draw(choiceContext, 4m, Owner, fromHandDraw: false);
		await PlayerCmd.GainEnergy(3m, Owner);
		await CreatureCmd.Heal(Owner.Creature, 2m);
		await PowerCmd.Apply<FocusPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, cardPlay.Card);
	}
}

/// <summary>回合内每当你获得一点能量，抽一张牌</summary>
public sealed partial class RzdiyHex091Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	// 原版没有「获得能量后」的模型 Hook（AfterModifyingEnergyGain 只在 ModifyEnergyGain 改了整数部分时才会被调到），
	// 因此用 Harmony Postfix 包住 PlayerCmd.GainEnergy 的返回任务，在原 GainEnergy 完成后按能量实际增量抽牌。
	[HarmonyPatch(typeof(PlayerCmd), nameof(PlayerCmd.GainEnergy), typeof(decimal), typeof(Player))]
	[HextechPatch("rzdiy-hex091.energy-draw", "功能饮料", Rune = typeof(RzdiyHex091Rune))]
	private static class EnergyGainDrawPatch
	{
		// 2026-12-22 round127：功能饮料（获得能量→抽等量牌）× 纯粹主义者（回合内抽牌→获得等量能量）会互喂成
		// 递归：GainEnergy→AfterGainAsync→Draw→Purist 拦抽牌→AfterPreventingDraw→GainEnergy→…，无限嵌套卡死。
		// 用 AsyncLocal 记「当前这条获得能量→抽牌」嵌套深度：只有再次进入（depth≥1）才算递归。
		// 递归命中时立刻停止继续抽牌，以受抑制的 GainEnergy 给玩家 99 能量（跳过本符文自己的后续抽牌），
		// 保留能量获得修正/其它监听；抑制标仅包在本次 GainEnergy 外，finally 还原，不泄漏到正常流程。
		private const int MaxEnergyDrawNesting = 1;
		private const decimal RecursionCompensationEnergy = 99m;
		private static readonly AsyncLocal<int> EnergyDrawNesting = new();
		private static readonly AsyncLocal<ulong> EnergyDrawOwnerNetId = new();
		private static readonly AsyncLocal<bool> SuppressEnergyDraw = new();

		private sealed class GainState
		{
			public Player Player = null!;
			public int EnergyBefore;
		}

		[HarmonyPrefix]
		private static void Prefix(Player player, out GainState? __state)
		{
			__state = null;
			if (SuppressEnergyDraw.Value
				|| player.Creature.IsDead
				|| player.PlayerCombatState == null
				|| player.Creature.CombatState == null
				|| player.Creature.CombatState.CurrentSide != CombatSide.Player
				|| CombatManager.Instance?.IsInProgress != true
				|| player.GetRelic<RzdiyHex091Rune>() is not { } rune
				|| rune.Owner != player)
			{
				return;
			}

			__state = new GainState { Player = player, EnergyBefore = player.PlayerCombatState.Energy };
		}

		[HarmonyPostfix]
		private static void Postfix(GainState? __state, ref Task __result)
		{
			if (__state != null)
			{
				__result = AfterGainAsync(__result, __state);
			}
		}

		private static async Task AfterGainAsync(Task original, GainState state)
		{
			await original;
			Player player = state.Player;
			if (player.Creature.IsDead || player.PlayerCombatState == null)
			{
				return;
			}

			int gained = player.PlayerCombatState.Energy - state.EnergyBefore;
			if (gained <= 0)
			{
				return;
			}

			// 按玩家 NetId 分桶：同一异步流里若另一名玩家合法获得能量，不应继承 A 的嵌套深度。
			int nesting = EnergyDrawOwnerNetId.Value == player.NetId ? EnergyDrawNesting.Value : 0;
			if (nesting >= MaxEnergyDrawNesting)
			{
				HextechLog.Warn("RzdiyHex091", $"energy->draw recursion detected: nesting={nesting} player={player.NetId} gained={gained}; stop recursion and grant +{RecursionCompensationEnergy} energy.");
				await GrantRecursionCompensationAsync(player);
				return;
			}

			ulong previousOwner = EnergyDrawOwnerNetId.Value;
			int previousNesting = EnergyDrawNesting.Value;
			EnergyDrawOwnerNetId.Value = player.NetId;
			EnergyDrawNesting.Value = nesting + 1;
			try
			{
				await CardPileCmd.Draw(new BlockingPlayerChoiceContext(), gained, player, fromHandDraw: false);
			}
			finally
			{
				EnergyDrawNesting.Value = previousNesting;
				EnergyDrawOwnerNetId.Value = previousOwner;
			}
		}

		private static async Task GrantRecursionCompensationAsync(Player player)
		{
			bool previous = SuppressEnergyDraw.Value;
			SuppressEnergyDraw.Value = true;
			try
			{
				await PlayerCmd.GainEnergy(RecursionCompensationEnergy, player);
				HextechLog.Info("RzdiyHex091", $"recursion stopped; granted +{RecursionCompensationEnergy} energy to player={player.NetId}; energyNow={player.PlayerCombatState?.Energy}");
			}
			catch (Exception ex)
			{
				HextechLog.Warn("RzdiyHex091", $"recursion compensation grant failed: {ex.GetType().Name}: {ex.Message}");
			}
			finally
			{
				SuppressEnergyDraw.Value = previous;
			}
		}
	}
}

/// <summary>卡牌可以无限强化（同more upgrade），每一场普通/精英/首领战胜利后，随机升级一/二/三张牌。</summary>
public sealed partial class RzdiyHex092Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	private const int UpgradeLevelCap = int.MaxValue;

	private int _victoryOrdinal;

	// 无限强化（同 more upgrade）：借鉴 HextechStarterUpgradeHooks 的多级升级做法，把持有者的卡牌 MaxUpgradeLevel 放宽到 int.MaxValue。
	// 原版 MaxUpgradeLevel>1 时标题会显示「牌名+n」并按 OnUpgrade 逐级成长。
	// 反序列化时 Owner 尚为空（逐级 UpgradeInternal 会触发 setter 上限检查），用 AsyncLocal 标记放行历史等级。
	private static readonly AsyncLocal<int> DeserializationDepth = new();

	// round150：DowngradeInternal 作用域：仅当 092 已不在场且该牌等级已超原版 MaxUpgradeLevel 时 +1 放宽。
	private static readonly AsyncLocal<int> DowngradeGraceDepth = new();

	private static int CapUpgradeLevel(int current)
	{
		return Math.Max(current, UpgradeLevelCap);
	}

	public override Task AfterCombatVictory(CombatRoom room)
	{
		if (Owner.Creature.IsDead)
		{
			return Task.CompletedTask;
		}

		int count = room.RoomType switch
		{
			RoomType.Monster => 1,
			RoomType.Elite => 2,
			RoomType.Boss => 3,
			_ => 0
		};
		if (count <= 0)
		{
			return Task.CompletedTask;
		}

		List<CardModel> upgradable = Owner.Deck.Cards.Where(static card => card.IsUpgradable).ToList();
		if (upgradable.Count == 0)
		{
			return Task.CompletedTask;
		}

		int ordinal = _victoryOrdinal++;
		List<CardModel> chosen = HextechStableRandom.PickDistinct(
			upgradable,
			count,
			(RunState)Owner.RunState,
			static card => card.Id.Entry,
			"rzdiy-hex092-victory-upgrade",
			HextechStableRandom.PlayerKey(Owner),
			Owner.RunState.CurrentActIndex.ToString(),
			Owner.RunState.ActFloor.ToString(),
			room.RoomType.ToString(),
			ordinal.ToString());
		if (chosen.Count == 0)
		{
			return Task.CompletedTask;
		}

		Flash();
		foreach (CardModel card in chosen)
		{
			CardCmd.Upgrade(card);
		}

		return Task.CompletedTask;
	}

	[HarmonyPatch(typeof(CardModel), nameof(CardModel.MaxUpgradeLevel), MethodType.Getter)]
	[HextechPatch("rzdiy-hex092.unlimited-upgrade", "登神长阶", Rune = typeof(RzdiyHex092Rune))]
	private static class MaxUpgradeLevelPatch
	{
		[HarmonyPostfix]
		private static void Postfix(CardModel __instance, ref int __result)
		{
			if (__result <= 0 || __instance.IsCanonical)
			{
				return;
			}

			// round150：092 被潘多拉/质变移除后，留下 CurrentUpgradeLevel > 基础上限的历史高等级牌。
			// 随机降级的 DowngradeInternal 会先清0再逐级 UpgradeInternal；这里在降级前缀开的小窗口内放宽到
			// 当前等级+1，让原版能安全降一级（此前会在 setter 的 max 检查处抛 InvalidOperationException）。
			if (DowngradeGraceDepth.Value > 0)
			{
				__result = Math.Max(__result, __instance.CurrentUpgradeLevel == int.MaxValue ? int.MaxValue : __instance.CurrentUpgradeLevel + 1);
				return;
			}

			Player? owner;
			try
			{
				owner = __instance.Owner;
			}
			catch (Exception)
			{
				return;
			}

			if (owner == null)
			{
				if (DeserializationDepth.Value > 0)
				{
					__result = CapUpgradeLevel(__result);
				}

				return;
			}

			if (HasUnlimitedUpgradeRune(owner))
			{
				__result = CapUpgradeLevel(__result);
			}
			else
			{
				// round150：失去 092 后历史高等级牌「以当前等级为上限」（不再增长，标题仍显示 +N；
				// 否则 MaxUpgradeLevel 回落到1，既显示成 + 又会在随机降级时越界）。
				__result = Math.Max(__result, __instance.CurrentUpgradeLevel);
			}
		}

		// round150：去掉 Godot.Engine.GetProcessFrames 帧缓存：MaxUpgradeLevel 是高频 getter，但直接
		// owner.GetRelic 只是一次很小的遗物表查找（本体 starter-upgrade 同款），还避免在无 Godot native 的
		// 测试/校验场景调用 Engine 静态构造崩溃。
		private static bool HasUnlimitedUpgradeRune(Player owner)
		{
			return owner.GetRelic<RzdiyHex092Rune>() != null;
		}
	}

	[HarmonyPatch(typeof(CardModel), nameof(CardModel.FromSerializable), typeof(SerializableCard))]
	[HextechPatch("rzdiy-hex092.unlimited-upgrade-load", "登神长阶", Rune = typeof(RzdiyHex092Rune))]
	private static class FromSerializablePatch
	{
		[HarmonyPrefix]
		private static void Prefix()
		{
			DeserializationDepth.Value++;
		}

		[HarmonyFinalizer]
		private static Exception? Finalizer(Exception? __exception)
		{
			DeserializationDepth.Value = Math.Max(0, DeserializationDepth.Value - 1);
			return __exception;
		}
	}


	// round150：失去 092 后的高等级“历史牌”遇随机降级（镜中倒影/Wongo/敌方升级海克斯）时，
	// 原版 DowngradeInternal 清0后补 num 级会在 CurrentUpgradeLevel setter 撞 MaxUpgradeLevel=1 抛异常。
	// 只在「无 092 且 CurrentUpgradeLevel > 原版 Max」时开一个前缀窗口放宽 +1，退出后恢复正常上限。
	[HarmonyPatch(typeof(CardModel), nameof(CardModel.DowngradeInternal), typeof(int))]
	[HextechPatch("rzdiy-hex092.orphan-downgrade-grace", "登神长阶", Rune = typeof(RzdiyHex092Rune))]
	private static class OrphanHighLevelDowngradePatch
	{
		[HarmonyPrefix]
		private static void Prefix(CardModel __instance, out bool __state)
		{
			__state = false;
			if (__instance.IsCanonical)
			{
				return;
			}

			Player? owner;
			try
			{
				owner = __instance.Owner;
			}
			catch (Exception)
			{
				return;
			}

			if (owner == null || owner.GetRelic<RzdiyHex092Rune>() != null)
			{
				return;
			}

			// 无 092 但牌仍是 >1 级（失去符文前的历史等级）：在降级窗口内放行，否则 DowngradeInternal 的
			// 清零重放循环会在 setter 的 MaxUpgradeLevel 检查处抛 InvalidOperationException。
			if (__instance.CurrentUpgradeLevel > 1)
			{
				__state = true;
				DowngradeGraceDepth.Value++;
			}
		}

		[HarmonyFinalizer]
		private static Exception? Finalizer(bool __state, Exception? __exception)
		{
			if (__state)
			{
				DowngradeGraceDepth.Value = Math.Max(0, DowngradeGraceDepth.Value - 1);
			}

			return __exception;
		}
	}
}

/// <summary>当你击杀敌人并且没有伤害溢出时，随机获得一个海克斯符文</summary>
public sealed partial class RzdiyHex093Rune : RzdiyHexBatchRune
{
	private int _pendingKillRewards;

	// Doom 秒杀走 AfterDiedToDoom，不产生 DamageResult。用它按 CombatId 去重；每场战斗开始/结束清空。
	private readonly HashSet<uint> _rewardedDoomKillIds = [];

	// 2026-12-21 round114：只有 DoomKill Prefix 时 Doom.Amount == Creature.CurrentHp 的「灾厄值==剩余生命」才算无溢出；
	// AfterDiedToDoom 时 HP 已为 0、DoomPower 已被移除，所以必须在 DoomPower.DoomKill 入口记录精确匹配的 CombatId。
	private static readonly HashSet<uint> DoomExactPreKillCombatIds = [];

	// 2026-12-22 round131：Doom 击杀后 AfterDiedToDoom 时 Power 已被移除（MinionPower 也是），必须在 DoomKill Prefix 预先记录非爪牙。
	private static readonly HashSet<uint> DoomNonMinionPreKillCombatIds = [];

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedPendingKillRewards
	{
		get => _pendingKillRewards;
		set => _pendingKillRewards = Math.Max(0, value);
	}

	protected override bool IsRoleAllowed(Player player) => true;

	public override Task BeforeCombatStart()
	{
		_rewardedDoomKillIds.Clear();
		DoomExactPreKillCombatIds.Clear();
		DoomNonMinionPreKillCombatIds.Clear();
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_rewardedDoomKillIds.Clear();
		DoomExactPreKillCombatIds.Clear();
		DoomNonMinionPreKillCombatIds.Clear();
		return Task.CompletedTask;
	}

	public override Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
	{
		if (Owner.Creature.IsDead
			|| target.Side != CombatSide.Enemy
			|| !result.WasTargetKilled
			|| result.OverkillDamage > 0
			|| !IsNonMinionEnemy(target)
			|| target.IsAlive
			|| (!IsDamageFromOwner(dealer, cardSource)
				&& !IsOwnerOrOwnPet(dealer)
				&& !IsOwnerDamageOverTimeKill(dealer, props, target, cardSource)))
		{
			return Task.CompletedTask;
		}

		Flash([target]);

		// 2026-12-22 round119：所有满足条件的击杀都先挂起，统一到 AfterCombatVictory 再发。
		// AfterDamageGiven 此时还在 CreatureCmd.Damage 的伤害结算里，后面才走 Kill/AfterDeath；
		// 多怪时立刻 RelicCmd.Obtain 会让 AfterObtained 在战斗未收尾时执行：AddCardCopiesToDeckOrHand
		// 会把「获得一张牌」当成临时战斗牌加入手牌（战后消失），附魔/变化只落到牌组副本，
		// 奖励界面/选牌也可能被打断。最后一击的旧 IsEnding 早退问题也在同一时点解决。
		// AfterCombatVictory 时 IsInProgress=false、PlayerCombatState 已收尾：获得牌/删牌/变化/附魔/
		// 奖励界面全部走正常战后上下文；累计 _pendingKillRewards 统一发，不会漏也不会重复。
		_pendingKillRewards++;
		return Task.CompletedTask;
	}

	// 毒/灼烧/下回合伤害等都有 dealer:null、cardSource:null、ValueProp.Unpowered 的相同形状；不能凭
	// 「目标身上有哪个 Power」OR 判定（毒与灼烧同时存在、或 HextechNextTurnDamagePower 的伤害会被误算）。
	// 灼烧用官方 HextechBurnPower.IsResolvingDamage（internal，反射取静态属性）；中毒用下面 PoisonPower.Trigger
	// 的前缀计数；其它无源 Unpowered 伤害一律不算。归属用 IsOwnerPowerSource（持有者给予过即可）。
	private bool IsOwnerDamageOverTimeKill(Creature? dealer, ValueProp props, Creature target, CardModel? cardSource)
	{
		if (dealer != null || cardSource != null || !props.HasFlag(ValueProp.Unpowered))
		{
			return false;
		}

		if (IsHextechBurnDamageResolving())
		{
			return IsOwnerPowerSource<HextechBurnPower>(target);
		}

		if (PoisonTriggerDepth.Value > 0)
		{
			return IsOwnerPowerSource<PoisonPower>(target);
		}

		return false;
	}

	private static readonly PropertyInfo? HextechBurnResolvingProperty = typeof(HextechBurnPower)
		.GetProperty("IsResolvingDamage", BindingFlags.Static | BindingFlags.NonPublic);

	private static bool IsHextechBurnDamageResolving()
	{
		return HextechBurnResolvingProperty?.GetValue(null) is true;
	}

	// 2026-12-21 round117：记录「当前正在 PoisonPower.Trigger 的伤害结算」。只给毒的一个 tick 期间 +1，
	// 正好覆盖 AfterDamageGiven；避免按 target 身上有没有 PoisonPower 乱认。
	private static readonly System.Threading.AsyncLocal<int> PoisonTriggerDepth = new();

	[HarmonyPatch(typeof(PoisonPower), nameof(PoisonPower.Trigger))]
	[HextechPatch("rzdiy-hex093.poison-kill-source", "弑神者", Rune = typeof(RzdiyHex093Rune))]
	private static class PoisonTriggerSourcePatch
	{
		[HarmonyPrefix]
		private static void Prefix()
		{
			PoisonTriggerDepth.Value++;
		}

		[HarmonyPostfix]
		private static void Postfix(ref Task __result)
		{
			__result = TrackPoisonAsync(__result);
		}

		private static async Task TrackPoisonAsync(Task original)
		{
			try
			{
				await original;
			}
			finally
			{
				PoisonTriggerDepth.Value--;
			}
		}
	}

	// 2026-12-21 round117（用户口径）：只要持有者玩家「给予过」这个效果（至少一条正向 PowerReceived
	// 记录的 Applier 属于持有者本人/宠物），该毒/灼烧/灾厄刚好击杀就生效；不要求 100% 独占，
	// 队友后来再叠也不抹掉持有者的贡献；若本场没有一条是持有者给的，则不生效。来源类型不筛：
	// 遗物/海克斯/锻造器等只要 Applier 归属持有者都算。无正向记录时回退现有 Power.Applier。
	private bool IsOwnerPowerSource<T>(Creature target) where T : PowerModel
	{
		bool sawAny = false;
		foreach (PowerReceivedEntry entry in CombatManager.Instance.History.Entries.OfType<PowerReceivedEntry>())
		{
			if (entry.Actor != target || entry.Amount <= 0m || entry.Power is not T)
			{
				continue;
			}

			sawAny = true;
			if (IsOwnerOrOwnPet(entry.Applier))
			{
				return true;
			}
		}

		if (sawAny)
		{
			return false;
		}

		return target.GetPower<T>()?.Applier is { } applier && IsOwnerOrOwnPet(applier);
	}

	// 对象引用相等优先；多人下跨客户端 Player 对象可能不是同一个实例，再按 Player.NetId 比。
	// 只认持有者的玩家召唤物/宠物，其它队友的 Creature 不算。
	private bool IsOwnerOrOwnPet(Creature? applier)
	{
		if (applier == null)
		{
			return false;
		}

		if (applier == Owner.Creature || applier.PetOwner == Owner)
		{
			return true;
		}

		Player? applierPlayer = applier.Player ?? applier.PetOwner;
		return applierPlayer != null && applierPlayer.NetId == Owner.NetId;
	}

	// 2026-12-22 round131：官方 Fatal 同款「非爪牙敌人」判定——Powers.All(ShouldOwnerDeathTriggerFatal())。
	// MinionPower / IllusionPower 的爪牙、ReattachPower 等返回 false；普通敌人（含无 power）为 true。
	private static bool IsNonMinionEnemy(Creature target)
		=> target.Side == CombatSide.Enemy && target.Powers.All(static power => power.ShouldOwnerDeathTriggerFatal());

	// DoomPower.DoomKill 走 CreatureCmd.Kill，不产生 DamageResult / AfterDamageGiven。
	// 在 AfterDiedToDoom 统一补记「你施加的灾厄」秒杀：只有 DoomKill 入口 Doom.Amount == CurrentHp 才算无溢出。
	public override Task AfterDiedToDoom(PlayerChoiceContext choiceContext, IReadOnlyList<Creature> creatures)
	{
		if (Owner.Creature.IsDead)
		{
			return Task.CompletedTask;
		}

		List<Creature> qualifying = [];
		foreach (Creature creature in creatures)
		{
			if (creature.CombatId is not uint combatId)
			{
				continue;
			}

			// 每个进入 AfterDiedToDoom 的 CombatId 都消费掉精确匹配标记；只认 DoomKill Prefix 时
			// Doom.Amount == CurrentHp 的灾厄秒杀，Doom 层数高于剩余生命（溢出）一律不算。
			bool exactDoom = DoomExactPreKillCombatIds.Remove(combatId);
			bool nonMinion = DoomNonMinionPreKillCombatIds.Remove(combatId);
			if (creature.Side != CombatSide.Enemy
				|| creature.IsAlive
				|| !exactDoom
				|| !nonMinion
				|| !_rewardedDoomKillIds.Add(combatId)
				|| !IsOwnerPowerSource<DoomPower>(creature))
			{
				continue;
			}

			qualifying.Add(creature);
		}

		if (qualifying.Count == 0)
		{
			return Task.CompletedTask;
		}

		Flash(qualifying);
		// round119：Doom 秒杀同样挂起到 AfterCombatVictory；多怪中段不立刻跑 AfterObtained。
		_pendingKillRewards += qualifying.Count;
		return Task.CompletedTask;
	}
	public override async Task AfterCombatVictory(CombatRoom room)
	{
		if (_pendingKillRewards <= 0 || Owner.Creature.IsDead)
		{
			return;
		}

		int count = _pendingKillRewards;
		_pendingKillRewards = 0;
		await GrantKillRewardsAsync(count, "rzdiy-hex093-kill-deferred");
	}

	private async Task GrantKillRewardsAsync(int count, string context)
	{
		List<Type> candidates = RzdiyHexCrossCharacterSupport.GetAllConfigurableTypes();
		if (candidates.Count == 0)
		{
			return;
		}

		await RzdiyHexCrossCharacterSupport.ObtainRandomRunes(Owner, candidates, count, context);
	}
	// 2026-12-21 round114：DoomPower.DoomKill 入口保存「灾厄值 == 当前生命」的 CombatId；AfterDiedToDoom 时
	// CurrentHp 已成 0、DoomPower 已被移除，靠这个精确匹配判断无溢出。HarmonyPatch 由 ModEntry 自动发现。
	[HarmonyPatch(typeof(DoomPower), nameof(DoomPower.DoomKill))]
	[HextechPatch("rzdiy-hex093.doom-exact-kill", "弑神者", Rune = typeof(RzdiyHex093Rune))]
	private static class DoomExactKillPatch
	{
		[HarmonyPrefix]
		private static void Prefix(IReadOnlyList<Creature> creatures)
		{
			foreach (Creature creature in creatures)
			{
				if (creature.CombatId is not uint combatId)
				{
					continue;
				}

				if (IsNonMinionEnemy(creature))
				{
					DoomNonMinionPreKillCombatIds.Add(combatId);
				}
				else
				{
					DoomNonMinionPreKillCombatIds.Remove(combatId);
				}

				DoomPower? doom = creature.GetPower<DoomPower>();
				if (!creature.IsDead && doom != null && doom.Amount == creature.CurrentHp)
				{
					DoomExactPreKillCombatIds.Add(combatId);
				}
				else
				{
					DoomExactPreKillCombatIds.Remove(combatId);
				}
			}
		}
	}

}

/// <summary>所有遗物每回合计数额外加二，获得随机四个计数遗物</summary>
public sealed partial class RzdiyHex094Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	private const int CounterBonus = 2;
	private const int RelicGrantCount = 4;

	// 2026-12-22 round132：苦无/手里剑/锁镰（镰刃）的 ShowCounter 只在战斗中为 true，选海克斯时（非战斗）会被漏掉。
	// 候选池用与战斗内 ShowCounter 等效的静态判定补齐这三件；其余计数遗物仍按 ShowCounter 判定。
	private static bool IsCounterRelicCandidate(RelicModel relic)
		=> relic.ShowCounter || relic is Kunai or Shuriken or Kusarigama;

	private static readonly MethodInfo? InvokeDisplayAmountChangedMethod =
		typeof(RelicModel).GetMethod("InvokeDisplayAmountChanged", BindingFlags.Instance | BindingFlags.NonPublic);

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		List<RelicModel> pool = ModelDb.AllRelics
			.Where(static relic => IsCounterRelicCandidate(relic))
			.Where(static relic => relic is not HextechRelicBase && !HextechRunesApi.IsHextechRelic(relic))
			.Where(static relic => relic.Rarity is RelicRarity.Common or RelicRarity.Uncommon or RelicRarity.Rare)
			.Where(relic => Owner.Relics.All(owned => owned.Id != relic.Id))
			.DistinctBy(static relic => relic.Id)
			.OrderBy(static relic => relic.Id.Entry, StringComparer.Ordinal)
			.ToList();
		if (pool.Count == 0)
		{
			return;
		}

		List<RelicModel> picked = HextechStableRandom.PickDistinct(
			pool,
			RelicGrantCount,
			(RunState)Owner.RunState,
			static relic => relic.Id.Entry,
			"rzdiy-hex094-counter-relics",
			HextechStableRandom.PlayerKey(Owner));
		if (picked.Count == 0)
		{
			return;
		}

		Flash();
		await RelicBundleGrantHelper.GrantRelics(Owner, picked.Select(static relic => relic.GetType()));
	}

	// 「所有遗物每回合计数额外加二」：每回合开始，对持有的所有 ShowCounter 遗物的 int 计数状态 +2。
	// 原版计数器分两类：SavedProperty（TurnsSeen/AttacksPlayed/TimesUsed 等）与每回合私有的内存计数（如 Kunai 的 _attacksPlayedThisTurn）；
	// 这里统一反射：先写可读写的 int 属性（setter 会刷新显示），再补没有属性包装的 int 字段，覆盖两类计数。
	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner || Owner.Creature.IsDead)
		{
			return;
		}

		bool changed = false;
		int penNibStacks = 0;
		int bookOfFiveRingsHeals = 0;
		bool lastingCandyArmed = false;
		foreach (RelicModel relic in Owner.Relics.ToList())
		{
			if (ReferenceEquals(relic, this) || !relic.ShowCounter)
			{
				continue;
			}

			// 2026-12-22 round132 门禁：HextechRelicBase 覆盖全部海克斯与锻造器（HextechForgeBase）。
			// 它们的 ShowCounter 是叠层数 SavedStackCount、任务/历史派生计数或内部状态位，不是原版「每回合计数遗物」的阈值计数器。
			// 例：锻造器 SavedStackCount 被 +2 会永久多叠 2 层；实验体 SavedRoomsEntered、061 的额外能量上限、忍术修炼的整局奖励计数同理，均不能碰。
			// 只对原版普通遗物加计数；海克斯与锻造器一概跳过。
			if (relic is HextechRelicBase || HextechRunesApi.IsHextechRelic(relic))
			{
				continue;
			}

			// round136：LetterOpener 在 AfterSideTurnStart 才把 SkillsPlayedThisTurn 清零（晚于本钩子），
			// 这里 +2 会被它立刻吃掉。改交下方 RzdiyHex094LetterOpenerLateBumpPatch 在清零后补 +2。
			if (relic is LetterOpener)
			{
				continue;
			}

			// round136：PaelsLegion 的 ShowCounter 来自私有 Cooldown；它不是阈值计数。
			// 未加门禁时每回合 Bump +2、它自身 AfterSideTurnStart 又 -1 → 冷却只增不减，格挡翻倍永远回不来。
			if (relic is MegaCrit.Sts2.Core.Models.Relics.PaelsLegion)
			{
				continue;
			}

			// 以下两项为历史遗留的 HextechRelicBase 特判（现已被上面的总门禁覆盖，保留以兼容旧结构）：
			// 本包两个不能盲加 int 的 ShowCounter：九龙是 9-bit 掩码（数值 +2 会点亮错误药品位）；忍术修炼另有历史派生计数/首奖位。
			if (relic is TrueNineDragonPowerRune)
			{
				continue;
			}
			if (relic is NinjutsuTrainingRune ninjutsu)
			{
				int ninjutsuCount = ReadIntCounter(ninjutsu, "SavedNinjutsuCount");
				if (ninjutsuCount >= 0)
				{
					int nextThreshold = ninjutsuCount < 6 ? 6 : ninjutsuCount < 10 ? 10 : int.MaxValue;
					int target = ninjutsuCount + CounterBonus;
					if (nextThreshold != int.MaxValue && target >= nextThreshold)
					{
						// 停回奖励阈值前一格，下一张相应小刀会走原版 ResolveThresholds 发奖。
						target = nextThreshold - 1;
					}
					WriteIntCounter(ninjutsu, "SavedNinjutsuCount", target);
					changed = true;
				}
				continue;
			}

			Dictionary<FieldInfo, int>? fieldsBefore = null;
			RelicStatus statusBefore = relic.Status;
			try
			{
				int displayBefore = ReadDisplayAmountSafe(relic);
				fieldsBefore = CaptureIntFields(relic);
				bool relicChanged = false;

				int penNibBefore = relic is PenNib penNib ? penNib.AttacksPlayed : -1;
				bool clamp = TryGetCounterClamp(relic, out string clampProperty, out int clampThreshold);
				int clampBefore = clamp ? ReadIntCounter(relic, clampProperty) : -1;
				bool hasHardCap = TryGetCounterHardCap(relic, out string hardCapProperty, out int hardCap);
				int hardCapBefore = hasHardCap ? ReadIntCounter(relic, hardCapProperty) : -1;

				relicChanged |= BumpCounterState(relic, CounterBonus) > 0;

				if (penNibBefore >= 0)
				{
					int crossed = (penNibBefore + CounterBonus) / 10 - penNibBefore / 10;
					if (crossed > 0 && Owner.GetRelic<RzdiyHex148Rune>() != null)
					{
						// 升级：钢笔尖把 10 次一循环改成“每 2 次攻击后置 9，下一次攻击双倍”。
						// 这里不能用 10 阈值 -> PenNib buff：148 的 setter 会在下一次攻击时把 2→9 再送一次
						// 触发（RzdiyPenNibPower 与 AttackToDouble 同击叠加/连击混乱）。
						// 148 在场：+2 直接钉到原版 148 的“就绪位”9（等价 ceil并阈：7→9、8→9、9→9）。
						WriteIntCounter(relic, nameof(PenNib.AttacksPlayed), 9);
					}
					else if (crossed > 0)
					{
						// 原版钢笔尖：+2 跨过 10 时 setter 把 8→0/9→1，但不会设 AttackToDouble，
						// 下一张攻击不翻倍。跨阈值就补 1 层“钢笔尖”buff（图标用钢笔尖遗物图标）。
						penNibStacks += crossed;
					}
				}
				else if (relic is BookOfFiveRings bookOfFiveRings
					&& clampBefore >= 0
					&& clampThreshold > 1)
				{
					// 五轮书是“每 5 张牌加牌 → 回复 20”：+2 跨过 5 的倍数时，不再卡 4（threshold-1）等玩家加牌，
					// 而是立刻补发原版 Heal，并把 CardsAdded 落到 crossing 之后的余数（照原版 % 语义）。
					int after = clampBefore + CounterBonus;
					int crossed = after / clampThreshold - clampBefore / clampThreshold;
					if (crossed > 0)
					{
						WriteIntCounter(relic, clampProperty, after % clampThreshold);
						bookOfFiveRingsHeals += crossed;
					}
				}
				else if (clamp
					&& clampBefore >= 0
					&& clampThreshold > 1
					&& (clampBefore % clampThreshold) + CounterBonus >= clampThreshold
					&& await TryTriggerCounterThresholdEffectAsync(choiceContext, relic, clampProperty, clampBefore, clampThreshold))
				{
					// 2026-12-22 round133：所有“跨阈值触发型”遗物都已由 helper 立即补发原版效果，并把计数写为余数/对应状态。
				}
				else if (clamp
					&& clampBefore >= 0
					&& clampThreshold > 1
					&& (clampBefore % clampThreshold) + CounterBonus >= clampThreshold
					&& (relic is PaelsWing or BrilliantScarf or LastingCandy))
				{
					// 2026-12-22 round133：通用「threshold−1」兜底已移除；此处只保留必须靠就绪态生效的 3 类：
					// PaelsWing（献祭下一次奖励才发，无法回合开始直接发）、BrilliantScarf（第6张牌免费看 ==threshold−1 状态）、
					// LastingCandy（下一场战斗奖励看 CombatRewardsSeen 奇偶）。不是“跨阈值触发型”，不能即时补发。
					if (relic is LastingCandy)
					{
						// LastingCandy 看 CombatRewardsSeen 奇偶（奇数=下一场战斗奖励多一张能力牌）。不靠 threshold−1，
						// 直接把跨阈后的值写成奇数（偶数就 +1），就绪标志/RzdiyLastingCandyPower 照旧。
						int armed = clampBefore + CounterBonus;
						if (armed % 2 == 0) armed++;
						WriteIntCounter(relic, clampProperty, armed);
						lastingCandyArmed = true;
						// LastingCandy.CombatRewardsSeen 的 setter 不会 InvokeDisplayAmountChanged；补一次刷新。
						try { InvokeDisplayAmountChangedMethod?.Invoke(relic, null); } catch (Exception) { }
					}
					else
					{
						// 只有 PaelsWing（无法在回合开始直接完成奖励）与 BrilliantScarf（第6张免费是 ==threshold−1 的持续状态）
						// 仍需写到就绪位；其余触发型已由 TryTriggerCounterThresholdEffectAsync 即时补发原版效果。
						WriteIntCounter(relic, clampProperty, clampThreshold - 1);
					}
				}

				// 通用“压制”（其它模组也适用）：不再只认写死类型表。外部模组若在自己的 DynamicVars 里声明了
				// 数字阈值（如 N 张牌/回合、N 次攻击…），本次 +2 从 < t 跨到 >= t 且候选阈值唯一时，
				// 回滚初乘并只添到 t-1，避免跨过阈值但没有原版 handler 的“溢出跳效果”。
				// 只对未知程序集做（本包/原版已有精确表）；多个候选阈值或重放后显示未到 t-1 就放弃或恢复快照。
				if (!clamp && penNibBefore < 0 && displayBefore >= 0
					&& relic.GetType().Assembly != typeof(RelicModel).Assembly
					&& relic.GetType().Assembly != typeof(RzdiyHex094Rune).Assembly
					&& TryInferForeignCounterClamp(relic, displayBefore, displayAfter: ReadDisplayAmountSafe(relic), out int inferredThreshold))
				{
					int desired = inferredThreshold - 1;
					int retryDelta = desired - displayBefore;
					RestoreIntFields(relic, fieldsBefore);
					relic.Status = statusBefore;
					try { InvokeDisplayAmountChangedMethod?.Invoke(relic, null); } catch (Exception) { }
					if (retryDelta > 0 && retryDelta < CounterBonus)
					{
						relicChanged |= BumpCounterState(relic, retryDelta) > 0;
					}
					else
					{
						relicChanged = false;
					}
					if (ReadDisplayAmountSafe(relic) != desired)
					{
						RestoreIntFields(relic, fieldsBefore);
					relic.Status = statusBefore;
						try { InvokeDisplayAmountChangedMethod?.Invoke(relic, null); } catch (Exception) { }
						relicChanged = false;
					}
					HextechLog.Info("Rzdiy094", $"Foreign counter inferred clamp: {relic.GetType().Name} before={displayBefore} after=+{CounterBonus} threshold={inferredThreshold} -> {desired}.");
				}

				if (hasHardCap && hardCapBefore > 0)
				{
					// 有硬上限的遗物（Girya maxLifts、WingedBoots 使用次数、Byrdpip 6、SwordOfStone 5）：
					// 加 2 后钉回 cap，避免计数越过满值（如 WingedBoots 显示 3-TimesUsed 为负数）。
					int hardCapAfter = ReadIntCounter(relic, hardCapProperty);
					if (hardCapAfter > hardCap) WriteIntCounter(relic, hardCapProperty, hardCap);
				}

				if (relic is MegaCrit.Sts2.Core.Models.Relics.Wuppy wuppy)
				{
					// Wuppy 上限 60（strongHp）：两格 HP 计数也不允许顶出满值。
					if (wuppy.CurrentHp > MegaCrit.Sts2.Core.Models.Relics.Wuppy.strongHp) wuppy.CurrentHp = MegaCrit.Sts2.Core.Models.Relics.Wuppy.strongHp;
					if (wuppy.MaxHp > MegaCrit.Sts2.Core.Models.Relics.Wuppy.strongHp) wuppy.MaxHp = MegaCrit.Sts2.Core.Models.Relics.Wuppy.strongHp;
				}

				// 不再用“DisplayAmount 必须变化”否决其它模组的计数 +2：那会把不少按战史/派生字段
				// 实时算显示数的扩展遗物直接回滚掉。可写的 int 计数照常 +2，异常见下：只有读数变负
				// 或处理抛异常（事务恢复）才恢复快照；显示没变也保留其真实计数改动。
				int displayAfter = ReadDisplayAmountSafe(relic);
				if (displayAfter == int.MinValue || (displayBefore >= 0 && displayAfter < 0))
				{
					RestoreIntFields(relic, fieldsBefore);
					relic.Status = statusBefore;
					try { InvokeDisplayAmountChangedMethod?.Invoke(relic, null); } catch (Exception) { }
					HextechLog.Warn("Rzdiy094", $"Counter bump reverted (DisplayAmount invalid: {displayAfter}) for {relic.GetType().Name}.");
					relicChanged = false;
				}

				changed |= relicChanged;
			}
			catch (Exception ex)
			{
				// 事务恢复：若 setter/读数中途抛错（含其它模组不接受的越界值），把这次已改的 int 全部还原，
				// 不能把半截状态留给遗物（这是“不会因为溢出而报错”的兜底）。
				if (fieldsBefore != null)
				{
					try
					{
						RestoreIntFields(relic, fieldsBefore);
						relic.Status = statusBefore;
					}
					catch (Exception)
					{
					}
					try { InvokeDisplayAmountChangedMethod?.Invoke(relic, null); } catch (Exception) { }
				}
				HextechLog.Warn("Rzdiy094", $"Counter bump rolled back for {relic.GetType().Name}: {ex.GetType().Name}: {ex.Message}");
			}
		}

		if (bookOfFiveRingsHeals > 0)
		{
			BookOfFiveRings? bookOfFiveRings = Owner.GetRelic<BookOfFiveRings>();
			if (bookOfFiveRings != null)
			{
				await CreatureCmd.Heal(Owner.Creature, bookOfFiveRings.DynamicVars["Heal"].BaseValue * bookOfFiveRingsHeals);
			}
		}

		if (penNibStacks > 0)
		{
			await PowerCmd.Apply<RzdiyPenNibPower>(choiceContext, Owner.Creature, penNibStacks, Owner.Creature, null);
		}

		if (lastingCandyArmed && Owner.Creature.GetPower<RzdiyLastingCandyPower>() == null)
		{
			// 与 TheHuntPower 同模式的展示型 buff：真正的额外能力牌仍由就绪后的原版 LastingCandy.TryModifyCardRewardOptions 发出。
			await PowerCmd.Apply<RzdiyLastingCandyPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, null);
		}

		if (changed)
		{
			Flash();
		}
	}

	/// <summary>
	/// 2026-12-22 round133：094 的 +2 跨过阈值时，原版很多触发都是「条件走完后才发效果」（AfterCardPlayed / AfterTurn ...）；
	/// 只写数会跳阈值、不归零、不触发。这里按原版代码即时补发对应效果，并写回正确的余数/状态：
	/// Nunchaku 能量1；IronClub 抽1；Metronome 全体30；Happy/FakeHappy 能量1；Pendulum 抽1；PollinousCore 抽2；
	/// FishingRod 随机升级1；ToyBox 融化1件蜡遗物；SwordOfStone → SwordOfJade；苦无敏捷1；手里剑力量1；
	/// OrnamentalFan 格挡4；锁镰 6 伤害；LetterOpener 全体5伤害。PaelsWing / BrilliantScarf / LastingCandy 属状态型，返回 false 交回法。
	/// </summary>
	private async Task<bool> TryTriggerCounterThresholdEffectAsync(PlayerChoiceContext choiceContext, RelicModel relic, string propertyName, int before, int threshold)
	{
		int after = before + CounterBonus;
		switch (relic)
		{
			case Nunchaku nunchaku:
				WriteIntCounter(relic, propertyName, after % threshold);
				await PlayerCmd.GainEnergy(nunchaku.DynamicVars.Energy.BaseValue, Owner);
				break;
			case IronClub:
				WriteIntCounter(relic, propertyName, after % threshold);
				await CardPileCmd.Draw(choiceContext, 1m, Owner);
				break;
			case Metronome metronome:
				WriteIntCounter(relic, propertyName, threshold);
				await CreatureCmd.Damage(choiceContext, Owner.Creature.CombatState.HittableEnemies, metronome.DynamicVars.Damage, Owner.Creature);
				break;
			case HappyFlower flower:
				WriteIntCounter(relic, propertyName, after % threshold);
				await PlayerCmd.GainEnergy(flower.DynamicVars.Energy.BaseValue, Owner);
				break;
			case FakeHappyFlower fakeFlower:
				WriteIntCounter(relic, propertyName, after % threshold);
				await PlayerCmd.GainEnergy(fakeFlower.DynamicVars.Energy.BaseValue, Owner);
				break;
			case Pendulum pendulum:
				WriteIntCounter(relic, propertyName, after % threshold);
				await CardPileCmd.Draw(choiceContext, pendulum.DynamicVars.Cards.BaseValue, Owner);
				break;
			case PollinousCore core:
				// round136：+2 可能过冲（before=3→after=5，threshold=4），必须写余数 after%threshold，不能一律写 0（会少抽一次）。
				WriteIntCounter(relic, propertyName, after % threshold);
				await CardPileCmd.Draw(choiceContext, core.DynamicVars.Cards.BaseValue, Owner);
				break;
			case TuningFork tuningFork:
				// round137：TuningFork 是 >= 触发（非 %==0）。+2 跨阈若不即时补格挡，SkillsPlayed 会一路涨到 18 层。
				WriteIntCounter(relic, propertyName, after % threshold);
				await CreatureCmd.GainBlock(Owner.Creature, tuningFork.DynamicVars.Block, null);
				break;
			case JossPaper jossPaper:
			{
				// round137：JossPaper 只在 AfterCardExhausted/回合末调 DrawIfThresholdMet 才 %=；094 直接 +2 不调它，
				// CardsExhausted 会一路累积到 33。跨阈时按原版 DrawIfThresholdMet 补抽 floor(after/threshold) 次并写余数。
				int draws = after / threshold;
				WriteIntCounter(relic, propertyName, after % threshold);
				if (draws > 0) await CardPileCmd.Draw(choiceContext, draws, Owner);
				break;
			}
			case FishingRod fishingRod:
			{
				WriteIntCounter(relic, propertyName, after % threshold);
				IEnumerable<CardModel> items = PileType.Deck.GetPile(Owner).Cards.Where(static c => c.IsUpgradable);
				CardModel? card = Owner.PlayerRng.NonCombatGeneration.NextItem(items);
				if (card != null) CardCmd.Upgrade(card);
				break;
			}
			case ToyBox toyBox:
			{
				int cap = toyBox.DynamicVars["Combats"].IntValue * toyBox.DynamicVars["Relics"].IntValue;
				// ToyBox 的 IsUsedUp 看绝对 CombatsSeen（上限 Combats*Relics=15），不能写余数否则永远用不完；写 after、到顶封 cap。
				WriteIntCounter(relic, propertyName, after >= cap ? cap : after);
				RelicModel? wax = Owner.Relics.FirstOrDefault(static r => r != null && r.IsWax && !r.IsMelted);
				if (wax != null) await RelicCmd.Melt(wax);
				break;
			}
			case SwordOfStone sword:
				await RelicCmd.Replace(sword, ModelDb.Relic<SwordOfJade>().ToMutable());
				break;
			case Kunai kunai:
				WriteIntCounter(relic, propertyName, after % threshold);
				await PowerCmd.Apply<DexterityPower>(choiceContext, kunai.Owner.Creature, kunai.DynamicVars.Dexterity.BaseValue, kunai.Owner.Creature, null);
				break;
			case Shuriken shuriken:
				WriteIntCounter(relic, propertyName, after % threshold);
				await PowerCmd.Apply<StrengthPower>(choiceContext, shuriken.Owner.Creature, shuriken.DynamicVars.Strength.BaseValue, shuriken.Owner.Creature, null);
				break;
			case OrnamentalFan fan:
				WriteIntCounter(relic, propertyName, after % threshold);
				await CreatureCmd.GainBlock(Owner.Creature, fan.DynamicVars.Block, null);
				break;
			case Kusarigama kusarigama:
			{
				WriteIntCounter(relic, propertyName, after % threshold);
				Creature? target = kusarigama.Owner.RunState.Rng.CombatTargets.NextItem(kusarigama.Owner.Creature.CombatState.HittableEnemies);
				if (target != null) await CreatureCmd.Damage(choiceContext, target, kusarigama.DynamicVars.Damage, kusarigama.Owner.Creature);
				break;
			}
			case LetterOpener opener:
				WriteIntCounter(relic, propertyName, after % threshold);
				await CreatureCmd.Damage(choiceContext, Owner.Creature.CombatState.HittableEnemies, opener.DynamicVars.Damage, Owner.Creature);
				break;
			default:
				return false;
		}
		HextechLog.Info("Rzdiy094", $"threshold crossing effect triggered: {relic.GetType().Name} before={before} +{CounterBonus}={after} threshold={threshold}.");
		return true;
	}

	/// <summary>
	/// 094 的 +2 可能跨过“按 %==0 / ==阈值 才结算”的计数遗物触发点；跨过去时原版不会补效果。
	/// 对这类遗物在跨阈值时改为停在阈值前一格（Active），下一次原版自然触发即可生效（钢笔尖另走 RzdiyPenNibPower）。
	/// </summary>
	// 只给“恰好踩中阈值才触发（== / 取模）”的遗物做 clamp。
	// GalacticDust 的 DisplayAmount 本身取 StarsSpent % 阈值（不会显示大数）；其 AfterStarsSpent 用 floor(StarsSpent/阈值) 一次结清，
	// 若 clamp 到 threshold-1=9，094 每回合 +2 会把它永远钉在 9（星系尘埃卡9），因此不含它。
	// round137：TuningFork 与 JossPaper 的 DisplayAmount 是绝对计数（>=触发、只减一次/%=），必须纳入 clamp+即时补发，
	// 否则 094 +2 不经过它们的 AfterCardPlayed/AfterCardExhausted/回合末 DrawIfThresholdMet，会显示 18/33 层。
	private static bool TryGetCounterClamp(RelicModel relic, out string propertyName, out int threshold)
	{
		switch (relic)
		{
			case Nunchaku nunchaku:
				propertyName = nameof(Nunchaku.AttacksPlayed); threshold = nunchaku.DynamicVars.Cards.IntValue; return true;
			case IronClub ironClub:
				propertyName = nameof(IronClub.CardsPlayed); threshold = ironClub.DynamicVars.Cards.IntValue; return true;
			case BookOfFiveRings rings:
				propertyName = nameof(BookOfFiveRings.CardsAdded); threshold = rings.DynamicVars.Cards.IntValue; return true;
			case Metronome metronome:
				propertyName = "OrbsChanneled"; threshold = metronome.DynamicVars["OrbCount"].IntValue; return true;
			case HappyFlower flower:
				propertyName = nameof(HappyFlower.TurnsSeen); threshold = flower.DynamicVars["Turns"].IntValue; return true;
			case FakeHappyFlower fakeFlower:
				propertyName = nameof(FakeHappyFlower.TurnsSeen); threshold = fakeFlower.DynamicVars["Turns"].IntValue; return true;
			case Pendulum pendulum:
				propertyName = nameof(Pendulum.TurnsSeen); threshold = pendulum.DynamicVars["Turns"].IntValue; return true;
			case FishingRod fishingRod:
				propertyName = nameof(FishingRod.CombatsSeen); threshold = fishingRod.DynamicVars["Combats"].IntValue; return true;
			case ToyBox toyBox:
				propertyName = nameof(ToyBox.CombatsSeen); threshold = toyBox.DynamicVars["Combats"].IntValue; return true;
			case PaelsWing wing:
				propertyName = nameof(PaelsWing.RewardsSacrificed); threshold = wing.DynamicVars["Sacrifices"].IntValue; return true;
			case SwordOfStone sword:
				propertyName = nameof(SwordOfStone.ElitesDefeated); threshold = sword.DynamicVars["Elites"].IntValue; return true;
			case BrilliantScarf scarf:
				propertyName = "CardsPlayedThisTurn"; threshold = scarf.DynamicVars.Cards.IntValue; return true;
			case PollinousCore core:
				propertyName = nameof(PollinousCore.TurnsSeen); threshold = core.DynamicVars["Turns"].IntValue; return true;
			case TuningFork tuningFork:
				// round137：原版 AfterCardPlayed 是 >=10 时给7格挡并只减一次10；+2 跨阈不即时补就显示18层。
				propertyName = nameof(TuningFork.SkillsPlayed); threshold = tuningFork.DynamicVars.Cards.IntValue; return true;
			case JossPaper jossPaper:
				// round137：原版 DrawIfThresholdMet 到5抽1并%=5；094 +2 必须立即按 after/5 补抽并写余数，否则见33层。
				propertyName = nameof(JossPaper.CardsExhausted); threshold = jossPaper.DynamicVars["ExhaustAmount"].IntValue; return true;
			case Kunai kunai:
				propertyName = "AttacksPlayedThisTurn"; threshold = kunai.DynamicVars.Cards.IntValue; return true;
			case Shuriken shuriken:
				propertyName = "AttacksPlayedThisTurn"; threshold = shuriken.DynamicVars.Cards.IntValue; return true;
			case OrnamentalFan fan:
				propertyName = "AttacksPlayedThisTurn"; threshold = fan.DynamicVars.Cards.IntValue; return true;
			case Kusarigama kusarigama:
				propertyName = "AttacksPlayedThisTurn"; threshold = kusarigama.DynamicVars.Cards.IntValue; return true;
			case LetterOpener opener:
				propertyName = "SkillsPlayedThisTurn"; threshold = opener.DynamicVars.Cards.IntValue; return true;
			case LastingCandy lastingCandy:
				// 吃不完的糖只看 CombatRewardsSeen%2；裸 +2 不改变奇偶 → 永远没有效果。
				// 入 clamp 表：+2 后钉回 threshold-1=1（就绪），让原版 TryModifyCardRewardOptions 每次战斗都补能力牌。
				propertyName = nameof(LastingCandy.CombatRewardsSeen); threshold = 2; return true;
			default:
				propertyName = string.Empty; threshold = 0; return false;
		}
	}

	/// <summary>
	/// 外部模组没有写死的 threshold 表：读取该遗物自己的 DynamicVars 数字，若本次 +2 让 DisplayAmount
	/// 从 &lt; t 跨到 &gt;= t，且 (displayBefore, displayAfter] 里只有一个候选值，就认为它是阈值。
	/// 回滚后只添到 t-1（同已知表的“停回生效前一格”）；不唯一则不猜，避免误伤。
	/// </summary>
	private static bool TryInferForeignCounterClamp(RelicModel relic, int displayBefore, int displayAfter, out int threshold)
	{
		threshold = 0;
		if (displayBefore < 0 || displayAfter <= displayBefore) return false;
		SortedSet<int> candidates = [];
		foreach (var pair in relic.DynamicVars)
		{
			int value = pair.Value.IntValue;
			if (value > 1 && value > displayBefore && value <= displayAfter)
			{
				candidates.Add(value);
			}
		}
		if (candidates.Count != 1) return false;
		threshold = candidates.Min;
		return true;
	}

	/// <summary>有明确硬上限的计数遗物：+2 后钉回 cap，不允许把满值计数顶出上限。</summary>
	private static bool TryGetCounterHardCap(RelicModel relic, out string propertyName, out int cap)
	{
		switch (relic)
		{
			case Girya girya:
				propertyName = nameof(Girya.TimesLifted); cap = Girya.maxLifts; return true;
			case WingedBoots boots:
				propertyName = nameof(WingedBoots.TimesUsed); cap = 3; return true;
			case MegaCrit.Sts2.Core.Models.Relics.Byrdpip byrdpip:
				propertyName = nameof(MegaCrit.Sts2.Core.Models.Relics.Byrdpip.SwoopsPlayed); cap = MegaCrit.Sts2.Core.Models.Relics.Byrdpip.playsToEvolve; return true;
			case SwordOfStone sword:
				propertyName = nameof(SwordOfStone.ElitesDefeated); cap = sword.DynamicVars["Elites"].IntValue; return true;
			default:
				propertyName = string.Empty; cap = 0; return false;
		}
	}

	private static int ReadIntCounter(RelicModel relic, string propertyName)
	{
		PropertyInfo? property = relic.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		return property?.GetValue(relic) is int value ? value : -1;
	}

	private static void WriteIntCounter(RelicModel relic, string propertyName, int value)
	{
		PropertyInfo? property = relic.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		property?.GetSetMethod(nonPublic: true)?.Invoke(relic, [value]);
	}

	internal static int BumpCounterState(RelicModel relic, int delta)
	{
		int changed = 0;
		// round136：BumpCounterState 只处理遗物自身声明的计数；此前无 DeclaredOnly 会把继承来的
		// CategorySortingId / EntrySortingId / StackCount / FloorAddedToDeck 也每回合 +2（FloorAddedToDeck 进联机 checksum）。
		FieldInfo[] intFields = relic.GetType()
			.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
			.Where(static field => field.FieldType == typeof(int))
			.ToArray();
		HashSet<FieldInfo> claimedFields = [];

		foreach (PropertyInfo property in relic.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
		{
			if (property.PropertyType != typeof(int)
				|| property.GetIndexParameters().Length > 0
				|| !property.CanRead
				|| !property.CanWrite)
			{
				continue;
			}

			try
			{
				MethodInfo? setter = property.GetSetMethod(nonPublic: true);
				if (setter == null || IsAuxiliaryCounterMember(relic, property.Name))
				{
					continue;
				}

				int value = (int)property.GetValue(relic)!;
				if ((long)value + delta > int.MaxValue)
				{
					// 防 int 溢出：到 int.MaxValue 后不再加。
					continue;
				}

				int[] beforeValues = intFields.Select(field => (int)(field.GetValue(relic) ?? 0)).ToArray();
				setter.Invoke(relic, [value + delta]);

				List<FieldInfo> touched = [];
				for (int fieldIndex = 0; fieldIndex < intFields.Length; fieldIndex++)
				{
					if ((int)(intFields[fieldIndex].GetValue(relic) ?? 0) != beforeValues[fieldIndex])
					{
						touched.Add(intFields[fieldIndex]);
					}
				}

				// 老版权限同名/不同名别名（如 HextechRunes 的 SavedStacks→_stacks、
				// GoldenSpatula 的 SavedBaseMaxHp + BaseMaxHp 同一字段）会重复 +2；若这次 setter
				// 碰到已经加过的字段，就撤销这次调用并跳过。
				if (touched.Any(claimedFields.Contains))
				{
					for (int fieldIndex = 0; fieldIndex < intFields.Length; fieldIndex++)
					{
						if ((int)(intFields[fieldIndex].GetValue(relic) ?? 0) != beforeValues[fieldIndex])
						{
							intFields[fieldIndex].SetValue(relic, beforeValues[fieldIndex]);
						}
					}
					continue;
				}

				// setter 因 clamp 恰好没改字段时（如已到上限），也要靠类型同名/后缀识别其底层字段，避免字段循环又加一次。
				foreach (FieldInfo field in intFields)
				{
					string bare = field.Name.TrimStart('_');
					if (bare.Length > 0
						&& (string.Equals(property.Name, bare, StringComparison.OrdinalIgnoreCase)
							|| property.Name.EndsWith(bare, StringComparison.OrdinalIgnoreCase)))
					{
						claimedFields.Add(field);
					}
				}

				foreach (FieldInfo field in touched)
				{
					claimedFields.Add(field);
				}
				changed++;
			}
			catch (Exception)
			{
				// 个别计数属性带校验/上限，不可写就跳过。
			}
		}

		foreach (FieldInfo field in intFields)
		{
			if (claimedFields.Contains(field) || field.IsInitOnly || field.IsLiteral || IsAuxiliaryCounterMember(relic, field.Name))
			{
				continue;
			}

			string fieldName = field.Name.TrimStart('_');
			if (fieldName.Contains("k__BackingField", StringComparison.Ordinal)
				|| fieldName.Contains("last", StringComparison.OrdinalIgnoreCase)
				|| fieldName.Contains("previous", StringComparison.OrdinalIgnoreCase)
				|| fieldName.Contains("round", StringComparison.OrdinalIgnoreCase))
			{
				// 非计数状态：上回合快照/上次回合号（Pocketwatch._cardsPlayedLastTurn、HextechRunes _lastProcRound 等）。
				continue;
			}

			try
			{
				int value = (int)(field.GetValue(relic) ?? 0);
				if ((long)value + delta > int.MaxValue)
				{
					continue;
				}
				field.SetValue(relic, value + delta);
				changed++;
			}
			catch (Exception)
			{
			}
		}

		if (changed > 0)
		{
			try
			{
				InvokeDisplayAmountChangedMethod?.Invoke(relic, null);
			}
			catch (Exception)
			{
			}
		}

		return changed;
	}

	/// <summary>
	/// 与阈值计数无关、不能当计数器 +2 的成员：JossPaper 的 EtherealCount 是回合末并入的暂存堆；
	/// SilverCrucible 的 TreasureRoomsEntered 是「去过宝箱房」判定；PaelsLegion 的 Cooldown 冷却（已整件跳过）。
	/// </summary>
	private static bool IsAuxiliaryCounterMember(RelicModel relic, string memberName)
	{
		return (relic is JossPaper && memberName is "EtherealCount" or "_etherealCount")
			|| (relic is SilverCrucible && memberName is "TreasureRoomsEntered" or "_treasureRoomsEntered")
			|| (relic is MegaCrit.Sts2.Core.Models.Relics.PaelsLegion && memberName is "Cooldown" or "_cooldown");
	}

	private static Dictionary<FieldInfo, int> CaptureIntFields(RelicModel relic)
	{
		Dictionary<FieldInfo, int> snapshot = [];
		foreach (FieldInfo field in relic.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
		{
			if (field.FieldType == typeof(int) && !field.IsLiteral)
			{
				snapshot[field] = (int)(field.GetValue(relic) ?? 0);
			}
		}
		return snapshot;
	}

	private static void RestoreIntFields(RelicModel relic, Dictionary<FieldInfo, int> snapshot)
	{
		foreach ((FieldInfo field, int value) in snapshot)
		{
			try
			{
				field.SetValue(relic, value);
			}
			catch (Exception)
			{
			}
		}
	}

	private static int ReadDisplayAmountSafe(RelicModel relic)
	{
		try
		{
			return relic.DisplayAmount;
		}
		catch (Exception)
		{
			return int.MinValue;
		}
	}

}

/// <summary>每当你有卡牌被删除时，可以额外选择一张牌删除；额外效果不会触发本效果。</summary>
public sealed partial class RzdiyHex096Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	private bool _selectingExtraRemoval;
	private static List<CardModel>? _pendingRemovalBatch;
	private static bool _promptingExtraRemoval;

	// 「每当你有卡牌被删除时」：原版所有删牌统一走 CardPileCmd.RemoveFromDeck → Hook.BeforeCardRemoved。
	// 2026-12-20 修复：Cook(选2张后逐张删)/融合者(选2张后批量删) 这类「先选多张，再逐张 RemoveFromDeck」流程，
	// 不能在每张 BeforeCardRemoved 里立刻弹额外删牌：外层其余待删牌还在 deck 中且马上会被删，
	// 选它会在外层第二次删除时抛空引用（Cook 异常后可反复点=火堆无限），融合者也会变成每删1张额外删1张（多删一张）。
	// 现在由 FromDeckForRemoval 的返回记录本批待删牌：前几张被删时只消数，等最后一张将删时才弹一次。
	public override async Task BeforeCardRemoved(CardModel card)
	{
		if (_selectingExtraRemoval || card.Owner != Owner || Owner.Creature.IsDead)
		{
			return;
		}

		if (_pendingRemovalBatch != null)
		{
			int index = _pendingRemovalBatch.FindIndex(candidate => ReferenceEquals(candidate, card));
			if (index >= 0)
			{
				_pendingRemovalBatch.RemoveAt(index);
				if (_pendingRemovalBatch.Count > 0)
				{
					return;
				}

				_pendingRemovalBatch = null;
			}
		}

		_selectingExtraRemoval = true;
		_promptingExtraRemoval = true;
		try
		{
			CardSelectorPrefs prefs = new(CardSelectorPrefs.RemoveSelectionPrompt, 1)
			{
				Cancelable = true,
				RequireManualConfirmation = true
			};
			List<CardModel> selected = (await CardSelectCmd.FromDeckForRemoval(Owner, prefs, candidate => candidate != card)).ToList();
			_promptingExtraRemoval = false;
			if (selected.Count == 0)
			{
				return;
			}

			Flash();
			foreach (CardModel extra in selected)
			{
				await CardPileCmd.RemoveFromDeck(extra);
			}
		}
		finally
		{
			_promptingExtraRemoval = false;
			_selectingExtraRemoval = false;
		}
	}

	// 记录「先选后删」的待删牌批次，供 BeforeCardRemoved 判断当前是不是最后一张。
	[HarmonyPatch(typeof(CardSelectCmd), nameof(CardSelectCmd.FromDeckForRemoval))]
	private static class BatchRemovalSelectionPatch
	{
		[HarmonyPostfix]
		private static void Postfix(ref Task<IEnumerable<CardModel>> __result)
		{
			__result = RecordAsync(__result);
		}

		private static async Task<IEnumerable<CardModel>> RecordAsync(Task<IEnumerable<CardModel>> original)
		{
			IEnumerable<CardModel> selected = await original;
			if (!_promptingExtraRemoval)
			{
				List<CardModel> list = selected.ToList();
				_pendingRemovalBatch = list.Count > 0 ? list : null;
			}

			return selected;
		}
	}
}

/// <summary>你的灾厄变为一半中毒</summary>
public sealed partial class RzdiyHex097Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => IsNecrobinderPlayer(player);

	private readonly Queue<(Creature Target, decimal Poison)> _pendingDoomConversions = new();

	public override Task BeforeCombatStart()
	{
		_pendingDoomConversions.Clear();
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_pendingDoomConversions.Clear();
		return Task.CompletedTask;
	}

	// 「你的灾厄」= 由你（持有者）施加的 DoomPower。把它按 50% 改为中毒：TryModify 里把本次 Doom 数值压成 0，
	// 再在 AfterModifyingPowerAmountReceived 里给同一目标补 PoisonPower。
	public override bool TryModifyPowerAmountReceived(PowerModel canonicalPower, Creature target, decimal amount, Creature? applier, out decimal modifiedAmount)
	{
		modifiedAmount = amount;
		if (RzdiyHex097098Compatibility.IsConverting)
		{
			return false;
		}
		if (canonicalPower is not DoomPower
			|| amount <= 0m
			|| target.Side != CombatSide.Enemy
			|| applier != Owner.Creature)
		{
			return false;
		}

		_pendingDoomConversions.Enqueue((target, Math.Floor(amount / 2m)));
		modifiedAmount = 0m;
		return true;
	}

	public override async Task AfterModifyingPowerAmountReceived(PowerModel power)
	{
		if (power is not DoomPower || _pendingDoomConversions.Count == 0)
		{
			return;
		}

		(Creature target, decimal poison) = _pendingDoomConversions.Dequeue();
		if (poison <= 0m || target.IsDead)
		{
			return;
		}

		Flash([target]);
		using (RzdiyHex097098Compatibility.BeginConversion())
		{
			await PowerCmd.Apply<PoisonPower>(new BlockingPlayerChoiceContext(), target, poison, Owner.Creature, null);
		}
	}
}

/// <summary>
/// 跨角色海克斯（081/082/083 共用）与随机海克斯发放的反射桥。
/// HextechRunes 的元数据目录和 RuneGrantHelper 都是 internal，独立包编译期访问不到；
/// 这里按类型名解析，找不到时安全退化为空操作/本地发放，不抛异常。
/// </summary>
internal static class RzdiyHexCrossCharacterSupport
{
	// 联机专属海克斯：单人时不得作为 081/082/083 的“其他角色专属”候选，也不能被其可用性放行。
	// 来源：原版 IsNetworkMultiplayer 可用的角色池符文 + 官方 4 个联机专属 + 本批 IsNetworkMultiplayer 限制的 8 个。
	private static readonly HashSet<Type> MultiplayerOnlyTypes =
	[
		typeof(InfectedPrismRune), typeof(HarmonicResonanceRune), typeof(DivineResonanceRune), typeof(EternalEchoRune),
		typeof(AllForYouRune), typeof(BlossomBladeRune), typeof(DiveBomberRune), typeof(DivineInterventionRune),
		typeof(FlexibilityRune), typeof(LargesseUpgradeRune), typeof(OurHealingRune), typeof(OutrageUpgradeRune), typeof(SonataRune),
		typeof(RzdiyHex002Rune), typeof(RzdiyHex003Rune), typeof(RzdiyHex004Rune), typeof(RzdiyHex005Rune), typeof(RzdiyHex006Rune),
		typeof(RzdiyHex047Rune), typeof(RzdiyHex127Rune), typeof(RzdiyHex133Rune),
		typeof(RzdiyHex055Rune)
	];

	internal static bool IsMultiplayerOnlyType(Type runeType) => MultiplayerOnlyTypes.Contains(runeType);

	private static readonly object MetadataLock = new();
	private static bool _metadataResolved;
	private static object? _metadata;

	internal static bool HasUnlock(Player player)
	{
		return player.GetRelic<RzdiyHex081Rune>() != null
			|| player.GetRelic<RzdiyHex082Rune>() != null
			|| player.GetRelic<RzdiyHex083Rune>() != null;
	}

	private static object? GetMetadata()
	{
		if (_metadataResolved)
		{
			return _metadata;
		}

		lock (MetadataLock)
		{
			if (_metadataResolved)
			{
				return _metadata;
			}

			try
			{
				Type? registry = typeof(HextechRelicBase).Assembly.GetType("HextechRunes.HextechContentRegistry");
				_metadata = registry?
					.GetProperty("PlayerRuneMetadata", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?
					.GetValue(null);
			}
			catch (Exception ex)
			{
				HextechLog.Warn("RzdiyCrossCharacter", $"Player rune metadata unavailable: {ex.GetType().Name}: {ex.Message}");
				_metadata = null;
			}

			_metadataResolved = true;
			return _metadata;
		}
	}

	private static IReadOnlyDictionary<HextechRarityTier, IReadOnlyList<Type>>? GetTypesByRarity(object metadata)
	{
		return metadata.GetType().GetProperty("TypesByRarity")?.GetValue(metadata)
			as IReadOnlyDictionary<HextechRarityTier, IReadOnlyList<Type>>;
	}

	private static IReadOnlySet<Type>? GetCharacterSpecificTypes(object metadata)
	{
		return metadata.GetType().GetProperty("CharacterSpecificTypes")?.GetValue(metadata) as IReadOnlySet<Type>;
	}

	private static IReadOnlyDictionary<PlayerRuneCharacterPool, IReadOnlyList<Type>>? GetTypesByCharacter(object metadata)
	{
		return metadata.GetType().GetProperty("TypesByCharacter")?.GetValue(metadata)
			as IReadOnlyDictionary<PlayerRuneCharacterPool, IReadOnlyList<Type>>;
	}

	private static bool IsConfigurable(object metadata, Type type)
	{
		try
		{
			object? result = metadata.GetType()
				.GetMethod("IsConfigurable", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?
				.Invoke(metadata, [type]);
			return result is true;
		}
		catch (Exception)
		{
			return false;
		}
	}

	private static PlayerRuneCharacterPool? GetPlayerCharacterPool(Player player)
	{
		ModelId id = player.Character.Id;
		if (id == ModelDb.GetId<Ironclad>()) return PlayerRuneCharacterPool.Ironclad;
		if (id == ModelDb.GetId<Silent>()) return PlayerRuneCharacterPool.Silent;
		if (id == ModelDb.GetId<Regent>()) return PlayerRuneCharacterPool.Regent;
		if (id == ModelDb.GetId<Defect>()) return PlayerRuneCharacterPool.Defect;
		if (id == ModelDb.GetId<Necrobinder>()) return PlayerRuneCharacterPool.Necrobinder;
#if STS2_113_OR_NEWER
		if (id == ModelDb.GetId<Fool>()) return PlayerRuneCharacterPool.Fool;
#endif
		return null;
	}

	private static bool IsAvailable(Type runeType, Player player)
	{
		try
		{
			RelicModel relic = ModelDb.GetById<RelicModel>(ModelDb.GetId(runeType));
			return relic is HextechRelicBase hextechRelic && hextechRelic.IsAvailableForPlayer(player);
		}
		catch (Exception)
		{
			return false;
		}
	}

	private static bool IsOtherRoleCharacterSpecific(object metadata, Type runeType, Player player)
	{
		IReadOnlySet<Type>? specific = GetCharacterSpecificTypes(metadata);
		if (specific == null || !specific.Contains(runeType))
		{
			return false;
		}

		IReadOnlyDictionary<PlayerRuneCharacterPool, IReadOnlyList<Type>>? byCharacter = GetTypesByCharacter(metadata);
		if (byCharacter == null)
		{
			return false;
		}

		PlayerRuneCharacterPool? myPool = GetPlayerCharacterPool(player);
		foreach ((PlayerRuneCharacterPool pool, IReadOnlyList<Type> types) in byCharacter)
		{
			if (types.Contains(runeType))
			{
				return myPool != pool;
			}
		}

		return false;
	}

	internal static bool IsOtherCharacterExclusiveType(Type runeType, Player player)
	{
		if (!HextechRelicBase.IsNetworkMultiplayerRun() && IsMultiplayerOnlyType(runeType))
		{
			return false;
		}

		object? metadata = GetMetadata();
		if (metadata == null)
		{
			return false;
		}

		if (typeof(RzdiyHexBatchRune).IsAssignableFrom(runeType))
		{
			// 2026-12-22 round129：071 真.铁斩波是通用海克斯，新增了按牌组（是否存在可附魔打击）的动态可用性；
			// 动态不可用不能当成「其他角色专属」被 081/082/083 的解锁/候选池重新放出来。
			if (runeType == typeof(RzdiyHex071Rune)) return false;

			// round136：不能再用「IsAvailable=false」直接当其他角色专属——049 的 IsRoleAllowed 还带「仅第一幕」、
			// 032 本身是通用单幕限制，会把非角色条件误判成其他角色专属（081/083 会把 049 当别人的符文发给 Defect 等）。
			// 用注册表自己记录的 CharacterPools（47 条角色专属；无角色池=通用/条件型）判定。
			PlayerRuneCharacterPool? requiredPool = HextechRunesrzdiy180.RzdiyBatchCatalog.GetCharacterPool(runeType);
			if (requiredPool is not { } pool)
			{
				return false;
			}
			return GetPlayerCharacterPool(player) != pool;
		}

		return IsOtherRoleCharacterSpecific(metadata, runeType, player) && !IsAvailable(runeType, player);
	}

	internal static List<Type> GetOtherCharacterExclusiveTypes(Player player, HextechRarityTier rarity)
	{
		List<Type> result = [];
		try
		{
			object? metadata = GetMetadata();
			if (metadata == null)
			{
				return result;
			}

			IReadOnlyDictionary<HextechRarityTier, IReadOnlyList<Type>>? byRarity = GetTypesByRarity(metadata);
			if (byRarity == null || !byRarity.TryGetValue(rarity, out IReadOnlyList<Type>? types))
			{
				return result;
			}

			HashSet<ModelId> owned = player.Relics.Select(static relic => relic.Id).ToHashSet();
			foreach (Type type in types)
			{
				if (!IsConfigurable(metadata, type) || owned.Contains(ModelDb.GetId(type)))
				{
					continue;
				}

				if (IsOtherCharacterExclusiveType(type, player))
				{
					result.Add(type);
				}
			}
		}
		catch (Exception ex)
		{
			HextechLog.Warn("RzdiyCrossCharacter", $"Failed to build other-character rune candidates: {ex.GetType().Name}: {ex.Message}");
		}

		return result;
	}

	internal static List<Type> GetAllConfigurableTypes()
	{
		List<Type> result = [];
		try
		{
			object? metadata = GetMetadata();
			if (metadata != null)
			{
				IReadOnlyDictionary<HextechRarityTier, IReadOnlyList<Type>>? byRarity = GetTypesByRarity(metadata);
				if (byRarity != null)
				{
					foreach (Type type in byRarity.Values.SelectMany(static list => list))
					{
						if (IsConfigurable(metadata, type) && !result.Contains(type))
						{
							result.Add(type);
						}
					}
				}
			}

			if (result.Count == 0)
			{
				result = typeof(HextechRelicBase).Assembly.GetTypes()
					.Where(static type => !type.IsAbstract && typeof(HextechRelicBase).IsAssignableFrom(type))
					.ToList();
			}
		}
		catch (Exception ex)
		{
			HextechLog.Warn("RzdiyCrossCharacter", $"Failed to build configurable rune list: {ex.GetType().Name}: {ex.Message}");
		}

		return result;
	}

	internal static List<RelicModel> BuildSelectionOptions(Player player, HextechRarityTier rarity)
	{
		try
		{
			Type? builder = typeof(HextechRelicBase).Assembly.GetType("HextechRunes.HextechRunePoolBuilder");
			MethodInfo? method = builder?.GetMethod("BuildSelectableRunesForRarity", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (method != null)
			{
				object? result = method.Invoke(null, [player, rarity, (RunState)player.RunState, null, false]);
				if (result is IEnumerable<RelicModel> options)
				{
					return options.ToList();
				}
			}
		}
		catch (Exception ex)
		{
			HextechLog.Warn("RzdiyCrossCharacter", $"Pool builder unavailable for {rarity}: {ex.GetType().Name}: {ex.Message}");
		}

		return BuildSelectionOptionsLocally(player, rarity);
	}

	internal static List<Type> GetSelectableRuneTypesForRarity(Player player, HextechRarityTier rarity)
	{
		try
		{
			Type? builder = typeof(HextechRelicBase).Assembly.GetType("HextechRunes.HextechRunePoolBuilder");
			MethodInfo? method = builder?.GetMethod("BuildSelectableRunePool", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (method != null)
			{
				object? result = method.Invoke(null, [player, rarity, (RunState)player.RunState, null]);
				if (result is IEnumerable<RelicModel> models)
				{
					return models.Select(static model => model.GetType()).Distinct().ToList();
				}
			}
		}
		catch (Exception ex)
		{
			HextechLog.Warn("RzdiyCrossCharacter", $"Selectable rune pool unavailable for {rarity}: {ex.GetType().Name}: {ex.Message}");
		}

		object? metadata = GetMetadata();
		if (metadata != null && GetTypesByRarity(metadata) is { } byRarity && byRarity.TryGetValue(rarity, out IReadOnlyList<Type>? types))
		{
			return types.Where(type => IsConfigurable(metadata, type)).ToList();
		}

		return [];
	}

	private static List<RelicModel> BuildSelectionOptionsLocally(Player player, HextechRarityTier rarity)
	{
		List<Type> types = GetOtherCharacterExclusiveTypes(player, rarity);
		List<Type> normal = GetAllConfigurableTypes().Where(type => !types.Contains(type)).ToList();
		List<Type> candidates = [.. normal, .. types];
		List<Type> available = candidates
			.Where(type => IsAvailable(type, player) || types.Contains(type))
			.Where(type => player.Relics.All(relic => relic.Id != ModelDb.GetId(type)))
			.Distinct()
			.ToList();
		if (available.Count == 0)
		{
			return [];
		}

		List<Type> picked = HextechStableRandom.PickDistinct(
			available,
			Math.Min(3, available.Count),
			(RunState)player.RunState,
			static type => ModelDb.GetId(type).Entry,
			"rzdiy-hex083-options",
			HextechStableRandom.PlayerKey(player),
			rarity.ToString());
		return picked.Select(static type => ModelDb.GetById<RelicModel>(ModelDb.GetId(type)).ToMutable()).ToList();
	}

	internal static async Task ObtainRandomRunes(Player player, IReadOnlyList<Type> candidateTypes, int count, string context)
	{
		if (count <= 0 || candidateTypes.Count == 0)
		{
			return;
		}

		try
		{
			Type? helper = typeof(HextechRelicBase).Assembly.GetType("HextechRunes.HextechRuneGrantHelper");
			MethodInfo? method = helper?
				.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
				.FirstOrDefault(static candidate =>
				{
					if (candidate.Name != "ObtainRandomRunes") return false;
					ParameterInfo[] parameters = candidate.GetParameters();
					return parameters.Length == 4
						&& parameters[0].ParameterType == typeof(Player)
						&& parameters[1].ParameterType == typeof(IEnumerable<Type>)
						&& parameters[2].ParameterType == typeof(int)
						&& parameters[3].ParameterType == typeof(string);
				});
			if (method != null)
			{
				Task task = (Task)method.Invoke(null, [player, candidateTypes, count, context])!;
				await task;
				return;
			}
		}
		catch (Exception ex)
		{
			HextechLog.Warn("RzdiyCrossCharacter", $"Random rune grant helper failed ({context}); falling back to local grant. {ex.GetType().Name}: {ex.Message}");
		}

		await ObtainRandomRunesLocally(player, candidateTypes, count, context);
	}

	private static async Task ObtainRandomRunesLocally(Player player, IReadOnlyList<Type> candidateTypes, int count, string context)
	{
		List<Type> pool = candidateTypes
			.Where(type => player.Relics.All(relic => relic.Id != ModelDb.GetId(type)))
			.Distinct()
			.ToList();
		if (pool.Count == 0)
		{
			return;
		}

		List<Type> picked = HextechStableRandom.PickDistinct(
			pool,
			count,
			(RunState)player.RunState,
			static type => ModelDb.GetId(type).Entry,
			"rzdiy-cross-character-grant",
			HextechStableRandom.PlayerKey(player),
			context);
		foreach (Type type in picked)
		{
			RelicModel relic = ModelDb.GetById<RelicModel>(ModelDb.GetId(type)).ToMutable();
			SaveManager.Instance.MarkRelicAsSeen(relic);
			await RelicCmd.Obtain(relic, player);
		}
	}
}

/// <summary>
/// 天鹅绒颈圈（VelvetChoker）没有可写 SavedProperty：DisplayAmount 和 ShouldPreventCardPlay 都实时读
/// GetCardsPlayedThisTurn()（战斗历史计数），所以 094 的 int 反射完全碰不到它。
/// 给这个“读计数器”加 094 的 +2，并封顶在它自己的 DynamicVars.Cards 阈值（6）：
/// 起手即计 2 张 → 整回合最多再打 4 张；不会显示/计算成 7、8 的溢出值。
/// </summary>
[HarmonyPatch(typeof(VelvetChoker), "GetCardsPlayedThisTurn")]
[HextechPatch("rzdiy-hex094.velvet-choker-counter", "尖端发明家-天鹅绒颈圈计数", Rune = typeof(RzdiyHex094Rune))]
internal static class RzdiyHex094VelvetChokerCounterPatch
{
	[HarmonyPostfix]
	private static void Postfix(VelvetChoker __instance, ref int __result)
	{
		if (!CombatManager.Instance.IsInProgress || __instance.Owner?.GetRelic<RzdiyHex094Rune>() == null)
		{
			return;
		}
		__result = Math.Min(__instance.DynamicVars.Cards.IntValue, __result + 2);
	}
}

/// <summary>
/// round136：LetterOpener 的 AfterSideTurnStart 在 094 的 AfterPlayerTurnStart 之后才把 SkillsPlayedThisTurn 清零，
/// 原先 094 的 +2 会在 Turn>=2 被立即吃掉。这里在清零后补回 +2（Turn 1 原文不清零，仍由 AfterPlayerTurnStart 处理）。
/// </summary>
[HarmonyPatch(typeof(LetterOpener), nameof(LetterOpener.AfterSideTurnStart))]
[HextechPatch("rzdiy-hex094.letter-opener-late-bump", "尖端发明家-开信刀轮末重置后补计数", Rune = typeof(RzdiyHex094Rune))]
internal static class RzdiyHex094LetterOpenerLateBumpPatch
{
	private static int _logged;

	[HarmonyPostfix]
	private static void Postfix(LetterOpener __instance, CombatSide side, IReadOnlyList<Creature> participants)
	{
		try
		{
			if (side != CombatSide.Player
				|| __instance.Owner?.Creature == null
				|| __instance.Owner.Creature.IsDead
				|| !participants.Contains(__instance.Owner.Creature)
				|| __instance.Owner.GetRelic<RzdiyHex094Rune>() == null
				|| __instance.Owner.PlayerCombatState.TurnNumber == 1)
			{
				return;
			}

			int changed = RzdiyHex094Rune.BumpCounterState(__instance, 2);
			if (changed > 0)
			{
				int n = System.Threading.Interlocked.Increment(ref _logged);
				if (n <= 5) HextechLog.Info("Rzdiy094", $"LetterOpener +2 applied after its turn reset (count={n}, display={__instance.DisplayAmount}).");
			}
		}
		catch (Exception ex)
		{
			HextechLog.Warn("Rzdiy094", $"LetterOpener late bump failed: {ex.GetType().Name}: {ex.Message}");
		}
	}
}

/// <summary>
/// 094 尖端发明家跨过钢笔尖阈值时授予的“下一张攻击牌双倍伤害”buff（原版无 PenNib buff，照 GigantificationPower 的 next-attack 结构写）。
/// 图标由 PackPowerIconHooks 重定向为原版 PenNib 遗物图标；PowerModel.Id = RZDIY_PEN_NIB_POWER。
/// </summary>
public sealed class RzdiyPenNibPower : PowerModel
{
	private sealed class Data
	{
		public AttackCommand? CommandToModify;
	}

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override object InitInternalData() => new Data();

	public override Task BeforeAttack(AttackCommand command)
	{
		if (command.ModelSource is not CardModel cardModel)
		{
			return Task.CompletedTask;
		}
		if (cardModel.Owner.Creature != Owner)
		{
			return Task.CompletedTask;
		}
		if (cardModel.Type != CardType.Attack)
		{
			return Task.CompletedTask;
		}
		if (!command.DamageProps.IsPoweredAttack())
		{
			return Task.CompletedTask;
		}

		Data data = GetInternalData<Data>();
		if (data.CommandToModify != null)
		{
			return Task.CompletedTask;
		}
		data.CommandToModify = command;
		return Task.CompletedTask;
	}

	public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
	{
		if (cardSource == null || cardSource.Owner.Creature != Owner || !props.IsPoweredAttack())
		{
			return 1m;
		}

		Data data = GetInternalData<Data>();
		if (data.CommandToModify == null || cardSource == data.CommandToModify.ModelSource)
		{
			// 原版 PenNib 的 AttackToDouble 若会在同一击也 ×2，则本 buff 只当“替代”不叠乘（避免 ×4）。
			PenNib? penNib = Owner.Player?.GetRelic<PenNib>();
			if (penNib != null && penNib.ModifyDamageMultiplicative(target, amount, props, dealer, cardSource, cardPlay) > 1m)
			{
				return 1m;
			}
			return 2m;
		}
		return 1m;
	}

	public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
	{
		Data data = GetInternalData<Data>();
		if (command == data.CommandToModify)
		{
			data.CommandToModify = null;
			await PowerCmd.Decrement(this);
		}
	}
}



/// <summary>
/// 094 给“吃不完的糖”跨过 2 阈值后挂上的展示型 buff（照 TheHuntPower 的展示 Power 结构）。
/// 实际效果仍由原版 LastingCandy.TryModifyCardRewardOptions 在 CombatRewardsSeen=1（就绪）时发放额外能力牌。
/// 图标由 PackPowerIconHooks 重定向为原版 LastingCandy 遗物图标；PowerModel.Id = RZDIY_LASTING_CANDY_POWER。
/// </summary>
public sealed class RzdiyLastingCandyPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;
}

/// <summary>
/// 097 生不如死 与 098 死期将至 同时持有时的转换防环：
/// 097 把 Doom 转成 Poison，098 又把 Poison 转回 Doom；若各自 AfterModifying 不加隔离，会无限嵌套。
/// 在“由本转换触发的 Apply”期间置 AsyncLocal 标记，另一端 TryModify 直接放行原样数值（不转换），
/// 使每次玩家施加的原始 power 只转换一次：Doom→一半 Poison；Poison→3 倍 Doom。
/// </summary>
internal static class RzdiyHex097098Compatibility
{
	private static readonly System.Threading.AsyncLocal<bool> InConversion = new();

	internal static bool IsConverting => InConversion.Value;

	internal static IDisposable BeginConversion()
	{
		bool previous = InConversion.Value;
		InConversion.Value = true;
		return new ConversionScope(previous);
	}

	private sealed class ConversionScope(bool previous) : IDisposable
	{
		public void Dispose() => InConversion.Value = previous;
	}
}
