using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.addons.mega_text;
using Godot;

namespace HextechRunesrzdiy220;

/// <summary>「登神长阶」（通用）：你的牌可以无限次升级；战胜普通敌人、精英、首领后，分别随机升级 1、2、3 张牌。</summary>
public sealed class RzdiyHex092Rune : PackHexRune
{
	private static readonly HextechScopedDepthGuard LoadingCard = new();
	private static readonly HextechScopedDepthGuard DowngradingOrphan = new();

	// 硬约束（用户要求，任何情况都不触发）：诅咒牌与状态牌永远不是「登神长阶负费牌」。
	// 它们不可升级、不进随机升级候选、不显示负费 UI 或描述、打出不回能，升级也不会把耗能降成负数；
	// 旧存档里被 092 升过级的诅咒/状态牌在读档时修复（见 CurseStatusRepairPatch）。
	private static bool IsCurseOrStatus(CardModel card) => card.Type is CardType.Curse or CardType.Status;

	// 「选择并确认」闸门：只有玩家已经在三选一界面确认选择、遗物栏里确实有「登神长阶」时，
	// 全局补丁（等级上限 / 标题 / 负费描述 / 负费 UI / 负费升级）才对该玩家自己的牌生效。
	private static bool OwnsConfirmedUnlimitedUpgrade(Player? player) => player?.GetRelic<RzdiyHex092Rune>() != null;

	/// <summary>这张牌的持有者是否已经确认拥有「登神长阶」——所有无限升级、负费逻辑的总闸门。</summary>
	private static bool IsUnlimitedUpgradeOwner(CardModel card)
	{
		return !card.IsCanonical && OwnsConfirmedUnlimitedUpgrade(card.Owner);
	}

		// 0.115.0 中，升级只有一次性效果、没有可成长数值的牌：
	//  - OnUpgrade 只调用 RemoveKeyword(Exhaust/Ethereal) 的 24 张；
	//  - OnUpgrade 只调用 AddKeyword(Retain/Innate) 的 27 张；
	//  - 武装（Armaments）：升级后手牌全部升级，升级本身没有数值成长（本体不 override OnUpgrade，手动列入）。
	// 这些牌只能升到 MAX（1 级）；不能再进入无限升级候选池，避免白白吃掉战胜后的升级次数。
	private static readonly HashSet<Type> MaxUpgradeCardTypes =
	[
		typeof(Apparition), typeof(Chill), typeof(DemonicShield), typeof(Discovery), typeof(EchoForm),
		typeof(Fusion), typeof(Hotfix), typeof(Ignition), typeof(KnowThyPlace), typeof(LockedIn),
		typeof(Mimic), typeof(Mirage), typeof(MythicForm), typeof(Prolong), typeof(Rainbow),
		typeof(Recall), typeof(SecretTechnique), typeof(SecretWeapon), typeof(SteadyCadence), typeof(ThinkingAhead),
		typeof(Transfigure), typeof(Underworld), typeof(VoidForm), typeof(Voltaic),
		typeof(Afterimage), typeof(Aggression), typeof(Anointed), typeof(Arsenal), typeof(BeaconOfHope),
		typeof(BigBang), typeof(CalculatedGamble), typeof(CallOfTheVoid), typeof(Dredge), typeof(Entropy),
		typeof(GoldAxe), typeof(HelloWorld), typeof(InfiniteBlades), typeof(Juggling), typeof(MachineLearning),
		typeof(MadScience), typeof(Monologue), typeof(Quiver), typeof(ReaperForm), typeof(RoyalGamble),
		typeof(Scrawl), typeof(Soulbound), typeof(Speedster), typeof(TimesUp), typeof(Tyranny),
		typeof(Wish), typeof(Wisp),
		typeof(Armaments)
	];

	private int _victoryOrdinal;

	public override Task AfterCombatVictory(CombatRoom room)
	{
		if (!OwnsConfirmedUnlimitedUpgrade(Owner))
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
		List<CardModel> upgradable = Owner.Deck.Cards
			.Where(static card => card.IsUpgradable && !IsCurseOrStatus(card))
			.ToList();
		if (Owner.Creature.IsDead || count == 0 || upgradable.Count == 0)
		{
			return Task.CompletedTask;
		}

		List<CardModel> chosen = HextechStableRandom.PickDistinct(
			upgradable,
			count,
			(RunState)Owner.RunState,
			HextechStableRandom.CardKey,
			"rzdiy-hex092-victory-upgrade",
			HextechStableRandom.PlayerKey(Owner),
			Owner.RunState.CurrentActIndex.ToString(),
			Owner.RunState.ActFloor.ToString(),
			room.RoomType.ToString(),
			_victoryOrdinal++.ToString());
		Flash();
		foreach (CardModel card in chosen)
		{
			CardCmd.Upgrade(card);
		}

		return Task.CompletedTask;
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Card.Owner != Owner || Owner.Creature.IsDead || IsCurseOrStatus(cardPlay.Card) || !IsUnlimitedUpgradeOwner(cardPlay.Card))
		{
			return;
		}

		if (!HasPlayableNegativeCost(cardPlay.Card))
		{
			return;
		}

		int cost = cardPlay.Card.EnergyCost.GetWithModifiers(CostModifiers.All);
		Flash();
		await PlayerCmd.GainEnergy(-cost, Owner);
	}

	/// <remarks>
	/// 等级上限大于 1 时原版会自动显示“牌名+N”并逐级成长。本体的起始牌升级只在上限仍是 1 时放宽到 999，
	/// 必须排在它后面，否则保住已有等级的那一步会让它误以为上限已经放宽过。
	/// </remarks>
	[HarmonyPatch(typeof(CardModel), nameof(CardModel.MaxUpgradeLevel), MethodType.Getter)]
	[PackPatch("rune.rzdiy-092.unlimited-upgrade", "登神长阶", Hexes = [typeof(RzdiyHex092Rune)])]
	private static class MaxUpgradeLevelPatch
	{
		[HarmonyPostfix]
		[HarmonyAfter(PackPatcher.HextechRunesHarmonyId)]
		private static void Postfix(CardModel __instance, ref int __result)
		{
			// 规范模型没有 Owner，读取会抛异常；上限为 0 的牌本来就不能升级。
			if (__result <= 0 || __instance.IsCanonical)
			{
				return;
			}

			// 诅咒牌与状态牌一律不可升级：有些第三方牌没把上限设 0（默认 1），在这里统一压掉；
			// 也不能被随机升级（AfterCombatVictory）选中。旧存档里已有的等级保留但不再增长。
			if (IsCurseOrStatus(__instance))
			{
				__result = Math.Max(0, __instance.CurrentUpgradeLevel);
				return;
			}

			if (DowngradingOrphan.IsActive)
			{
				__result = Math.Max(__result, __instance.CurrentUpgradeLevel + 1);
			}
			else if (__instance.Owner is not { } owner)
			{
				if (LoadingCard.IsActive)
				{
					// 只放宽到「当前等级 + 1」，够原版逐级升回存档等级即可；不把无限升级额度泄漏给正在读的每一张牌。
					__result = Math.Max(__result, __instance.CurrentUpgradeLevel + 1);
				}
			}
			else
			{
				// 失去本海克斯后，已有的高等级以当前等级为上限，不再增长。
				if (!OwnsConfirmedUnlimitedUpgrade(owner))
				{
					__result = Math.Max(__result, __instance.CurrentUpgradeLevel);
				}
				else if (MaxUpgradeCardTypes.Contains(__instance.GetType()))
				{
					// 一次性升级牌（仅移除消耗/虚无、仅获得保留/固有、武装）只能升一次；旧存档的高等级继续保留，不再增长。
					__result = Math.Max(1, __instance.CurrentUpgradeLevel);
				}
				else
				{
					__result = int.MaxValue;
				}
			}
		}
	}

	/// <remarks>读档时先逐级升回存档里的等级，之后才指定 Owner。这期间查不到海克斯，不放宽上限的话第 2 级就会抛异常，存档读不出来。</remarks>
	[HarmonyPatch(typeof(CardModel), nameof(CardModel.FromSerializable), typeof(SerializableCard))]
	[PackPatch("rune.rzdiy-092.unlimited-upgrade-load", "登神长阶", Hexes = [typeof(RzdiyHex092Rune)])]
	private static class LoadCardPatch
	{
		[HarmonyPrefix]
		private static void Prefix()
		{
			LoadingCard.Enter();
		}

		[HarmonyFinalizer]
		private static void Finalizer()
		{
			LoadingCard.Exit();
		}
	}

	/// <remarks>
	/// 降级时原版先把等级清零，再逐级升到目标等级。没有本海克斯时上限跟着当前等级一起归零，升到第 2 级就会抛异常，
	/// 所以降级期间把上限放宽到“当前等级 + 1”，刚好够原版升回去。
	/// </remarks>
	[HarmonyPatch(typeof(CardModel), nameof(CardModel.DowngradeInternal), typeof(int))]
	[PackPatch("rune.rzdiy-092.orphan-downgrade", "登神长阶", Hexes = [typeof(RzdiyHex092Rune)])]
	private static class OrphanDowngradePatch
	{
		[HarmonyPrefix]
		private static void Prefix(CardModel __instance, out bool __state)
		{
			__state = !__instance.IsCanonical
				&& __instance.CurrentUpgradeLevel > 1
				&& !OwnsConfirmedUnlimitedUpgrade(__instance.Owner);
			if (__state)
			{
				DowngradingOrphan.Enter();
			}
		}

		[HarmonyFinalizer]
		private static void Finalizer(bool __state)
		{
			if (__state)
			{
				DowngradingOrphan.Exit();
			}
		}
	}

	/// <summary>
	/// 是否是「登神长阶」把耗能从 0 再降下去产生的真负费。
	/// 不能打出的牌用 -1 耗能占位（如进阶之灾等诅咒、不能打出的状态牌），它们不能升级也打不出，
	/// 不能因此显示负费、追加负费说明或靠打出回能量。
	/// </summary>
	private static bool HasPlayableNegativeCost(CardModel card)
	{
		return CanUpgradeToNegativeCost(card) && card.EnergyCost.GetWithModifiers(CostModifiers.All) < 0;
	}

	/// <summary>该牌能否被「登神长阶」的升级降成负费（排除不能打出的牌与 X 费牌）。</summary>
	private static bool CanUpgradeToNegativeCost(CardModel card)
	{
		return (IsUnlimitedUpgradeOwner(card) || IsReplayingWithoutOwner(card))
			&& !IsCurseOrStatus(card)
			&& !card.EnergyCost.CostsX
			&& card.EnergyCost.Canonical >= 0
			&& !card.Keywords.Contains(CardKeyword.Unplayable);
	}

	// 读档（CardModel.FromSerializable）逐级重放升级时 Owner 还没指定（Player.PopulateDeck 才挂 Owner），
	// 原版会把 base 夹回 0，负费就丢了（读档、联机 SerializableCard 往返都会把 energyCost 从 -N 变 0 → checksum 不一致）。
	// 降级重放同理：失去 092 后 DowngradingOrphan 期间也要按原等级把负费升回来。
	private static bool IsReplayingWithoutOwner(CardModel card)
	{
		return !card.IsCanonical && card.Owner is null && (LoadingCard.IsActive || DowngradingOrphan.IsActive);
	}

	private static void AppendNegativeCostDescription(CardModel card, ref string description)
	{
		if (IsCurseOrStatus(card) || !IsUnlimitedUpgradeOwner(card) || !HasPlayableNegativeCost(card))
		{
			return;
		}

		int cost = card.EnergyCost.GetWithModifiers(CostModifiers.All);

		LocString suffix = new("cards", "RZDIY_092_NEGATIVE_COST.description");
		suffix.Add("Amount", -cost);
		string text = suffix.GetFormattedText();
		description = string.IsNullOrEmpty(description) ? text : description + "\n" + text;
	}

	[HarmonyPatch(typeof(CardEnergyCost), nameof(CardEnergyCost.UpgradeBy), typeof(int))]
	[PackPatch("rune.rzdiy-092.negative-cost-upgrade", "登神长阶", Hexes = [typeof(RzdiyHex092Rune)])]
	private static class NegativeCostUpgradePatch
	{
		[HarmonyPrefix]
		private static void Prefix(CardEnergyCost __instance, out int __state)
		{
			__state = VanillaMembers.EnergyCostBase?.GetValue(__instance) is int value ? value : int.MinValue;
		}

		[HarmonyPostfix]
		private static void Postfix(CardEnergyCost __instance, int addend, int __state)
		{
			// 首次升级只到 0；降到 0 后（CurrentUpgradeLevel 已 >1）之后的每次升级再沿原减费量进入负费。
			if (addend >= 0 || __state > 0 || __state == int.MinValue
				|| VanillaMembers.EnergyCostCard?.GetValue(__instance) is not CardModel { CurrentUpgradeLevel: > 1 } card
				|| !CanUpgradeToNegativeCost(card))
			{
				return;
			}

			__instance.SetCustomBaseCost(__state + addend);
		}
	}


	/// <summary>
	/// 硬限制：诅咒牌与状态牌的耗能永远不为负数。旧存档里被 092 降成负数的牌在此夹回 0
	/// （读档时 <see cref="CurseStatusRepairPatch"/> 还会把它们写回标准值）。
	/// </summary>
	[HarmonyPatch(typeof(CardEnergyCost), nameof(CardEnergyCost.GetWithModifiers), typeof(CostModifiers))]
	[PackPatch("rune.rzdiy-092.curse-status-nonnegative", "登神长阶", Hexes = [typeof(RzdiyHex092Rune)])]
	private static class NonNegativeCurseStatusCostPatch
	{
		[HarmonyPostfix]
		private static void Postfix(CardEnergyCost __instance, ref int __result)
		{
			if (__result >= 0
				|| VanillaMembers.EnergyCostCard?.GetValue(__instance) is not CardModel card
				|| !IsCurseOrStatus(card)
				|| card.EnergyCost.Canonical < 0)
			{
				return;
			}

			__result = 0;
		}
	}

	/// <summary>读档修复：旧存档里被 092 升过级的诅咒/状态牌，清掉无用的升级等级并把被降成负数的耗能还原。</summary>
	[HarmonyPatch(typeof(CardModel), nameof(CardModel.FromSerializable), typeof(SerializableCard))]
	[PackPatch("rune.rzdiy-092.curse-status-repair", "登神长阶", Hexes = [typeof(RzdiyHex092Rune)])]
	private static class CurseStatusRepairPatch
	{
		[HarmonyPostfix]
		private static void Postfix(CardModel __result)
		{
			if (!IsCurseOrStatus(__result))
			{
				return;
			}

			try
			{
				if (__result.CurrentUpgradeLevel > 0)
				{
					__result.DowngradeInternal(__result.CurrentUpgradeLevel);
				}

				if (__result.EnergyCost.Canonical >= 0
					&& __result.EnergyCost.GetWithModifiers(CostModifiers.None) < 0)
				{
					__result.EnergyCost.SetCustomBaseCost(__result.EnergyCost.Canonical);
				}
			}
			catch (Exception ex)
			{
				PackLog.Warn("Rzdiy092", $"curse/status repair skipped: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}

	[HarmonyPatch(typeof(CardModel), nameof(CardModel.GetDescriptionForPile), typeof(PileType), typeof(Creature))]
	[PackPatch("rune.rzdiy-092.negative-cost-description", "登神长阶", Hexes = [typeof(RzdiyHex092Rune)])]
	private static class NegativeCostDescriptionPatch
	{
		[HarmonyPostfix]
		private static void Postfix(CardModel __instance, ref string __result)
		{
			AppendNegativeCostDescription(__instance, ref __result);
		}
	}

	[HarmonyPatch(typeof(CardModel), nameof(CardModel.GetDescriptionForUpgradePreview))]
	[PackPatch("rune.rzdiy-092.negative-cost-preview", "登神长阶", Hexes = [typeof(RzdiyHex092Rune)])]
	private static class NegativeCostPreviewPatch
	{
		[HarmonyPostfix]
		private static void Postfix(CardModel __instance, ref string __result)
		{
			AppendNegativeCostDescription(__instance, ref __result);
		}
	}

	[HarmonyPatch(typeof(CardModel), nameof(CardModel.Title), MethodType.Getter)]
	[PackPatch("rune.rzdiy-092.keyword-only-max-title", "登神长阶", Hexes = [typeof(RzdiyHex092Rune)])]
	private static class KeywordOnlyMaxTitlePatch
	{
		[HarmonyPostfix]
		private static void Postfix(CardModel __instance, ref string __result)
		{
			if (IsUnlimitedUpgradeOwner(__instance)
				&& __instance.CurrentUpgradeLevel > 0
				&& MaxUpgradeCardTypes.Contains(__instance.GetType()))
			{
				__result = __instance.TitleLocString.GetFormattedText() + ".MAX";
			}
		}
	}

	[HarmonyPatch(typeof(NCard), "UpdateEnergyCostVisuals")]
	[PackPatch("rune.rzdiy-092.negative-cost-ui", "登神长阶", Hexes = [typeof(RzdiyHex092Rune)])]
	private static class NegativeCostUiPatch
	{
		[HarmonyPostfix]
		private static void Postfix(NCard __instance)
		{
			if (__instance.Visibility != ModelVisibility.Visible || __instance.Model is not { } card)
			{
				return;
			}

			if (!IsUnlimitedUpgradeOwner(card) || !HasPlayableNegativeCost(card))
			{
				return;
			}

			int cost = card.EnergyCost.GetWithModifiers(CostModifiers.All);

			if (VanillaMembers.CardEnergyLabel?.GetValue(__instance) is not MegaLabel label
				|| VanillaMembers.CardEnergyIcon?.GetValue(__instance) is not TextureRect icon)
			{
				return;
			}

			label.SetTextAutoSize(cost.ToString());
			icon.Visible = true;
			label.AddThemeColorOverride(ThemeConstants.Label.FontColor, StsColors.green);
			label.AddThemeColorOverride(ThemeConstants.Label.FontOutlineColor, StsColors.energyGreenOutline);
		}
	}
}
