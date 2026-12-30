using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunesrzdiy220;

/// <summary>树叶药膏目标选择用的最小卡牌状态（便于纯逻辑回归）。</summary>
internal readonly record struct LeafyPoulticeCardState(bool IsBasic, bool IsStrike, bool IsDefend, bool IsTransformable);

internal readonly record struct LeafyPoulticeTargets(int? StrikeIndex, int? DefendIndex)
{
	internal bool HasAny => StrikeIndex.HasValue || DefendIndex.HasValue;
}

/// <summary>
/// 树叶药膏的安全变牌规则。原版直接取牌库中第一张基础打击与第一张基础防御，不检查 IsTransformable：
/// 营养汤（TezcatarasEmber）会给全部基础打击附加 Eternal，牌库中的 Eternal 牌不可变化，CardTransformation 构造会直接抛异常；
/// 同一张牌若同时带打击与防御标签，原版还会把它选两次。这里统一只选可变化的牌并按索引去重。
/// </summary>
internal static class LeafyPoulticeCompatRules
{
	internal static LeafyPoulticeTargets ChooseTargets(IReadOnlyList<LeafyPoulticeCardState> cards)
	{
		int? strike = null;
		int? defend = null;
		for (int i = 0; i < cards.Count; i++)
		{
			LeafyPoulticeCardState card = cards[i];
			if (!card.IsBasic || !card.IsTransformable)
			{
				continue;
			}

			if (strike == null && card.IsStrike)
			{
				strike = i;
				continue;
			}

			if (defend == null && card.IsDefend && strike != i)
			{
				defend = i;
			}
		}

		return new LeafyPoulticeTargets(strike, defend);
	}

	internal static bool HasAnyTransformableTarget(IReadOnlyList<LeafyPoulticeCardState> cards)
	{
		return ChooseTargets(cards).HasAny;
	}

	/// <summary>
	/// 原版路径是否会在安全上出问题：没有任何可选项（原版会白扣最大生命）、原版选中的打击/防御不可变化、
	/// 或原版把同一张牌同时当作打击与防御（会重复构造同一张牌的变牌）。返回 true 时由安全路径接管。
	/// </summary>
	internal static bool NeedsSafePath(IReadOnlyList<LeafyPoulticeCardState> cards)
	{
		int? baseStrike = null;
		int? baseDefend = null;
		for (int i = 0; i < cards.Count; i++)
		{
			LeafyPoulticeCardState card = cards[i];
			if (!card.IsBasic)
			{
				continue;
			}

			if (baseStrike == null && card.IsStrike)
			{
				baseStrike = i;
			}

			if (baseDefend == null && card.IsDefend)
			{
				baseDefend = i;
			}
		}

		if (baseStrike == null && baseDefend == null)
		{
			return true;
		}

		if (baseStrike.HasValue && baseDefend.HasValue && baseStrike.Value == baseDefend.Value)
		{
			return true;
		}

		if (baseStrike is int strike && !cards[strike].IsTransformable)
		{
			return true;
		}

		return baseDefend is int defend && !cards[defend].IsTransformable;
	}
}

/// <summary>
/// 树叶药膏（0.115.0 本体遗物）的兼容保护：只在原版会抛异常、重复选牌或无事可做时接管，正常情况仍走原版。
/// 修复营养汤（Eternal 打击）导致无法变牌、以及宝库/宝藏发掘/涅奥的遗产等后置发放路径拿到药膏时的异常；
/// 新增“可发放判定”供各遗物池跳过没有可变化目标的药膏。
/// </summary>
internal static class LeafyPoulticeCompat
{
	private const string LogTag = "LeafyPoulticeCompat";

	[HarmonyPatch(typeof(LeafyPoultice), nameof(LeafyPoultice.AfterObtained))]
	[PackPatch("shared.leafy-poultice.safe-transform", "树叶药膏：只变化可变化的打击/防御（营养汤等 Eternal 兼容）", CopiesVanillaLogic = true)]
	private static class LeafyPoulticeTransformGuardPatch
	{
		[HarmonyPrefix]
		[HarmonyPriority(Priority.Low)]
		private static bool Prefix(LeafyPoultice __instance, ref Task __result)
		{
			try
			{
				Player owner = __instance.Owner;
				if (!LeafyPoulticeCompatRules.NeedsSafePath(ReadDeckStates(owner)))
				{
					return true;
				}

				__result = SafeAfterObtainedAsync(__instance, owner);
				return false;
			}
			catch (Exception ex)
			{
				PackLog.Warn(LogTag, $"leafy poultice guard check failed; falling back to vanilla: {ex.GetType().Name}: {ex.Message}");
				return true;
			}
		}
	}

	/// <summary>供 AncientRelicSetup/遗物池判断：当前牌库是否还有至少一张可变化的基础打击或基础防御。</summary>
	internal static bool HasTransformableTarget(Player owner)
	{
		try
		{
			return LeafyPoulticeCompatRules.HasAnyTransformableTarget(ReadDeckStates(owner));
		}
		catch (Exception ex)
		{
			PackLog.Warn(LogTag, $"leafy poultice availability check failed; keeping candidate: {ex.GetType().Name}: {ex.Message}");
			return true;
		}
	}

	/// <summary>
	/// 涅奥事件（开局先古之民）的「诅咒」选项也遵守同一可发放判定：牌库完全没有可变化的基础打击/防御时，
	/// 不再从诅咒选项里随机到树叶药膏（否则会拿到一件只扣 12 最大生命、不产生任何变牌的空转遗物）。
	/// 其它遗物、标准起手牌组与先古之民池（025 枚举时 Owner 为 null）不受影响。
	/// </summary>
	[HarmonyPatch(typeof(Neow), "get_CurseOptions")]
	[PackPatch("shared.leafy-poultice.neow-filter", "树叶药膏：无可用基础打击/防御目标时涅奥事件不提供")]
	private static class NeowLeafyPoulticeFilterPatch
	{
		[HarmonyPostfix]
		private static void Postfix(Neow __instance, ref IEnumerable<EventOption> __result)
		{
			try
			{
				Player? owner = __instance.Owner;
				if (owner == null || LeafyPoulticeCompat.HasTransformableTarget(owner))
				{
					return;
				}
				__result = __result.Where(static option => option.Relic is not LeafyPoultice).ToList();
			}
			catch (Exception ex)
			{
				PackLog.Warn(LogTag, $"neow leafy poultice filter failed; keeping options: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}
	
	private static async Task SafeAfterObtainedAsync(LeafyPoultice relic, Player owner)
	{
		try
		{
			List<CardModel> deck = ReadDeck(owner);
			LeafyPoulticeTargets targets = LeafyPoulticeCompatRules.ChooseTargets(ToStates(deck));
			if (!targets.HasAny)
			{
				PackLog.Info(LogTag, $"skipped leafy poultice for player {owner.NetId}: no transformable Basic Strike/Defend.");
				return;
			}

			// 与本体一致：先失去最大生命，再读取牌库构造变牌；牌库在失去最大生命期间变化时重新挑选。
			await CreatureCmd.LoseMaxHp(new ThrowingPlayerChoiceContext(), owner.Creature, relic.DynamicVars.MaxHp.BaseValue, null);

			List<CardModel> currentDeck = ReadDeck(owner);
			LeafyPoulticeTargets currentTargets = LeafyPoulticeCompatRules.ChooseTargets(ToStates(currentDeck));
			List<CardTransformation> transformations = new(2);
			if (currentTargets.StrikeIndex is int strikeIndex)
			{
				transformations.Add(new CardTransformation(currentDeck[strikeIndex]));
			}

			if (currentTargets.DefendIndex is int defendIndex)
			{
				transformations.Add(new CardTransformation(currentDeck[defendIndex]));
			}

			if (transformations.Count == 0)
			{
				PackLog.Info(LogTag, $"skipped leafy poultice transform for player {owner.NetId}: no transformable target remained.");
				return;
			}

			await CardCmd.Transform(transformations, owner.PlayerRng.Transformations);
		}
		catch (Exception ex)
		{
			// 与其它兼容补丁一致：奖赏/挖掘/事件不能因单件遗物效果中断；失败只记日志。
			PackLog.Warn(LogTag, $"safe leafy poultice failed: {ex.GetType().Name}: {ex.Message}");
		}
	}

	private static List<CardModel> ReadDeck(Player owner)
	{
		return PileType.Deck.GetPile(owner).Cards.ToList();
	}

	private static List<LeafyPoulticeCardState> ReadDeckStates(Player owner)
	{
		return ToStates(ReadDeck(owner));
	}

	private static List<LeafyPoulticeCardState> ToStates(IReadOnlyList<CardModel> cards)
	{
		List<LeafyPoulticeCardState> states = new(cards.Count);
		foreach (CardModel card in cards)
		{
			states.Add(new LeafyPoulticeCardState(
				card.Rarity == CardRarity.Basic,
				card.Tags.Contains(CardTag.Strike),
				card.Tags.Contains(CardTag.Defend),
				card.IsTransformable));
		}

		return states;
	}
}
