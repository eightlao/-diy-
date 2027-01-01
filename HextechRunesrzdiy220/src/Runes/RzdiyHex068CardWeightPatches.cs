using System.Reflection;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Random;

namespace HextechRunesrzdiy220;

/// <summary>
/// 创造与匕首（068）新体系卡牌权重：新体系的罕见（Uncommon）与稀有（Rare）牌在卡牌奖励与商店中权重 ×2。
/// 通过替换 CardFactory 的抽选步骤实现；非 068 玩家、或 068 但无新体系牌时仍走原版逻辑。
/// </summary>
internal static class RzdiyHex068CardWeights
{
	internal static readonly MethodInfo? RollForRarityMethod = PackReflection.Method(
		typeof(CardFactory), "RollForRarity", typeof(Player), typeof(CardCreationOptions), typeof(HashSet<CardRarity>));

	internal static readonly MethodInfo? GetNextAllowedRarityMethod = PackReflection.Method(
		typeof(CardFactory), "GetNextAllowedRarity", typeof(CardRarity), typeof(Func<CardRarity, bool>));

	internal static readonly MethodInfo? RollForUpgradeMethod = PackReflection.Method(
		typeof(CardFactory), "RollForUpgrade", typeof(Player), typeof(CardModel), typeof(decimal), typeof(Rng));

	internal static bool IsBindingAvailable => RollForRarityMethod != null && GetNextAllowedRarityMethod != null && RollForUpgradeMethod != null;

	/// <summary>按权重抽一张牌：新体系蓝/金稀有度 ×2，其余 ×1；只消耗一次 RNG（与 NextItem 同阶）。</summary>
	internal static CardModel? PickWeightedCard(Player player, IReadOnlyList<CardModel> items, Rng rng)
	{
		if (items.Count == 0)
		{
			return null;
		}

		List<int> weights = new(items.Count);
		int totalWeight = 0;
		foreach (CardModel item in items)
		{
			int weight = RzdiyHex068Rules.GetCardWeightMultiplier(player, item);
			weights.Add(weight);
			totalWeight = checked(totalWeight + weight);
		}

		if (totalWeight <= 0)
		{
			return rng.NextItem(items);
		}

		int roll = rng.NextInt(0, totalWeight);
		int index = RzdiyHex068Rules.SelectWeightedIndex(weights, roll);
		return items[index];
	}

	internal static List<int> GetWeightTable(Player player, IReadOnlyList<CardModel> items)
	{
		List<int> weights = new(items.Count);
		foreach (CardModel item in items)
		{
			weights.Add(RzdiyHex068Rules.GetCardWeightMultiplier(player, item));
		}

		return weights;
	}
}

[HarmonyPatch]
[PackPatch("rune.rzdiy-068.card-reward-weight", "创造与匕首：新体系罕见/稀有牌权重 ×2（卡牌奖励）", Hexes = [typeof(RzdiyHex068Rune)], CopiesVanillaLogic = true)]
internal static class RzdiyHex068CardRewardWeightPatch
{
	[HarmonyTargetMethod]
	private static MethodBase? TargetMethod() => PackReflection.Method(
		typeof(CardFactory), "CreateForReward", typeof(Player), typeof(IEnumerable<CardModel>), typeof(CardCreationOptions));

	[HarmonyPrefix]
	[HarmonyPriority(Priority.Low)]
	private static bool Prefix(Player player, IEnumerable<CardModel> blacklist, CardCreationOptions options, ref CardModel __result)
	{
		if (!RzdiyHex068Rules.IsActive(player) || !RzdiyHex068CardWeights.IsBindingAvailable)
		{
			return true;
		}

		try
		{
			options = Hook.ModifyCardRewardCreationOptions(player.RunState, player, options);
			IEnumerable<CardModel> possible = options.GetPossibleCards(player).Except(blacklist).ToList();
			possible = possible.Where(card => card.IsAllowedInRun(player.RunState)).ToArray();
			IEnumerable<CardModel> items;
			if (options.RarityOdds == CardRarityOddsType.Uniform)
			{
				items = possible.Where(card => card.Rarity != CardRarity.Basic && card.Rarity != CardRarity.Ancient);
			}
			else
			{
				HashSet<CardRarity> allowedRarities = possible.Select(card => card.Rarity).ToHashSet();
				CardRarity selectedRarity = (CardRarity)RzdiyHex068CardWeights.RollForRarityMethod!.Invoke(null, [player, options, allowedRarities])!;
				if (selectedRarity == CardRarity.None)
				{
					throw new InvalidOperationException($"Tried to create a card for a reward, but no valid rarity was available. Odds: {options.RarityOdds}");
				}

				items = possible.Where(card => card.Rarity == selectedRarity);
			}

			Rng rng = options.RngOverride ?? player.PlayerRng.Rewards;
			CardModel? chosen = RzdiyHex068CardWeights.PickWeightedCard(player, items.ToList(), rng);
			if (chosen == null)
			{
				throw new InvalidOperationException("Tried to create a card for a reward, but no valid card was available.");
			}

			__result = player.RunState.CreateCard(chosen, player);
			return false;
		}
		catch (Exception ex)
		{
			PackLog.Warn("Hex068", $"card reward weighting failed; falling back to vanilla: {ex.GetType().Name}: {ex.Message}");
			return true;
		}
	}
}

[HarmonyPatch]
[PackPatch("rune.rzdiy-068.merchant-type-weight", "创造与匕首：新体系罕见/稀有牌权重 ×2（商店按类型）", Hexes = [typeof(RzdiyHex068Rune)], CopiesVanillaLogic = true)]
internal static class RzdiyHex068MerchantTypeWeightPatch
{
	[HarmonyTargetMethod]
	private static MethodBase? TargetMethod() => PackReflection.Method(
		typeof(CardFactory), "CreateForMerchant", typeof(Player), typeof(IEnumerable<CardModel>), typeof(IEnumerable<CardModel>), typeof(CardType));

	[HarmonyPrefix]
	[HarmonyPriority(Priority.Low)]
	private static bool Prefix(Player player, IEnumerable<CardModel> options, IEnumerable<CardModel> blacklist, CardType type, ref CardCreationResult __result)
	{
		if (!RzdiyHex068Rules.IsActive(player) || !RzdiyHex068CardWeights.IsBindingAvailable)
		{
			return true;
		}

		try
		{
			options = Hook.ModifyMerchantCardPool(player.RunState, player, options);
			options = options.Where(card => card.Rarity != CardRarity.Basic);
			options = options.Where(card => card.IsAllowedInRun(player.RunState));
			options = options.Except(blacklist);
			CardModel[] available = options.ToArray();
			CardRarity rolled = player.PlayerOdds.CardRarity.RollWithoutChangingFutureOdds(CardRarityOddsType.Shop, player.PlayerRng.Shops);
			CardRarity modified = Hook.ModifyMerchantCardRarity(player.RunState, player, rolled);
			Func<CardRarity, bool> allowed = rarity => available.Any(card => card.Rarity == rarity && card.Type == type);
			CardRarity rarity = (CardRarity)RzdiyHex068CardWeights.GetNextAllowedRarityMethod!.Invoke(null, [modified, allowed])!;
			if (rarity == CardRarity.None)
			{
				throw new InvalidOperationException($"Can't generate valid rarity for merchant card type {type}.");
			}

			List<CardModel> items = available.Where(card => card.Rarity == rarity && card.Type == type).ToList();
			CardModel? chosen = RzdiyHex068CardWeights.PickWeightedCard(player, items, player.PlayerRng.Shops);
			if (chosen == null)
			{
				throw new InvalidOperationException($"Can't generate merchant card for type {type}.");
			}

			CardModel card = player.RunState.CreateCard(chosen, player);
			RzdiyHex068CardWeights.RollForUpgradeMethod!.Invoke(null, [player, card, -999999999m, player.PlayerRng.Shops]);
			__result = new CardCreationResult(card);
			return false;
		}
		catch (Exception ex)
		{
			PackLog.Warn("Hex068", $"merchant type weighting failed; falling back to vanilla: {ex.GetType().Name}: {ex.Message}");
			return true;
		}
	}
}

[HarmonyPatch]
[PackPatch("rune.rzdiy-068.merchant-rarity-weight", "创造与匕首：新体系罕见/稀有牌权重 ×2（商店指定稀有度）", Hexes = [typeof(RzdiyHex068Rune)], CopiesVanillaLogic = true)]
internal static class RzdiyHex068MerchantRarityWeightPatch
{
	[HarmonyTargetMethod]
	private static MethodBase? TargetMethod() => PackReflection.Method(
		typeof(CardFactory), "CreateForMerchant", typeof(Player), typeof(IEnumerable<CardModel>), typeof(IEnumerable<CardModel>), typeof(CardRarity));

	[HarmonyPrefix]
	[HarmonyPriority(Priority.Low)]
	private static bool Prefix(Player player, IEnumerable<CardModel> options, IEnumerable<CardModel> blacklist, CardRarity rarity, ref CardCreationResult __result)
	{
		if (!RzdiyHex068Rules.IsActive(player) || !RzdiyHex068CardWeights.IsBindingAvailable)
		{
			return true;
		}

		try
		{
			options = Hook.ModifyMerchantCardPool(player.RunState, player, options);
			options = options.Where(card => card.Rarity != CardRarity.Basic);
			options = options.Where(card => card.IsAllowedInRun(player.RunState));
			options = options.Except(blacklist);
			CardModel[] available = options.ToArray();
			CardRarity modified = Hook.ModifyMerchantCardRarity(player.RunState, player, rarity);
			List<CardModel> items = available.Where(card => card.Rarity == modified).ToList();
			CardModel? chosen = RzdiyHex068CardWeights.PickWeightedCard(player, items, player.PlayerRng.Shops);
			if (chosen == null)
			{
				throw new InvalidOperationException($"Can't generate merchant card with rarity {modified}.");
			}

			CardModel card = player.RunState.CreateCard(chosen, player);
			RzdiyHex068CardWeights.RollForUpgradeMethod!.Invoke(null, [player, card, -999999999m, player.PlayerRng.Shops]);
			__result = new CardCreationResult(card);
			return false;
		}
		catch (Exception ex)
		{
			PackLog.Warn("Hex068", $"merchant rarity weighting failed; falling back to vanilla: {ex.GetType().Name}: {ex.Message}");
			return true;
		}
	}
}
