using System.Reflection;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.PotionPools;
using MegaCrit.Sts2.Core.Models.Potions;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Unlocks;

namespace HextechRunesrzdiy220;

/// <summary>创造与匕首（068）药水替换：猎人移除毒药水并加入储君的无色体系药水；储君移除辉星药水并加入猎人的小刀体系药水。</summary>
internal static class RzdiyHex068PotionRules
{
	private static readonly MethodInfo? PotionRewardSetter = PackReflection.Setter(typeof(PotionReward), "Potion");

	internal static bool PotionRewardSetterAvailable => PotionRewardSetter != null;

	internal static Player? FindPlayerByUnlockState(UnlockState unlockState)
	{
		return RunManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault(player => ReferenceEquals(player.UnlockState, unlockState));
	}

	internal static PotionModel? GetGainedPotion(Player player)
	{
		return player.Character switch
		{
			Silent => ModelDb.Potion<CosmicConcoction>(),
			Regent => ModelDb.Potion<CunningPotion>(),
			_ => null
		};
	}

	/// <summary>从角色池 + 共享池的候选里移除被换掉的药水，并追加换来的药水（保留单份）。</summary>
	internal static List<PotionModel> AdjustOptions(Player player, IEnumerable<PotionModel> options)
	{
		List<PotionModel> adjusted = [];
		HashSet<ModelId> seen = [];
		foreach (PotionModel potion in options)
		{
			if (RzdiyHex068Rules.IsRemovedPotion(player, potion))
			{
				continue;
			}

			if (seen.Add(potion.Id))
			{
				adjusted.Add(potion);
			}
		}

		if (RzdiyHex068Rules.IsActive(player) && GetGainedPotion(player) is { } gained && seen.Add(gained.Id))
		{
			adjusted.Add(gained);
		}

		return adjusted;
	}

	/// <summary>角色池路径（含直接拼池的 6 个事件）：移除旧体系药水并追加新体系药水。</summary>
	internal static List<PotionModel> AdjustCharacterPool(Player player, IEnumerable<PotionModel> options)
	{
		List<PotionModel> adjusted = options.Where(potion => !RzdiyHex068Rules.IsRemovedPotion(player, potion)).ToList();
		if (RzdiyHex068Rules.IsActive(player) && GetGainedPotion(player) is { } gained && adjusted.All(potion => potion.Id != gained.Id))
		{
			adjusted.Add(gained);
		}

		return adjusted;
	}

	/// <summary>事件/奖励里已经直接构造好的被移除药水：换成对应的新体系药水（可变副本）。</summary>
	internal static PotionModel? AdjustExplicitReward(Player player, PotionModel potion)
	{
		if (!RzdiyHex068Rules.IsRemovedPotion(player, potion))
		{
			return potion;
		}

		return GetGainedPotion(player)?.ToMutable();
	}

	internal static void ApplyExplicitRewardReplacement(PotionReward reward, Player player, PotionModel potion)
	{
		PotionModel? replacement = AdjustExplicitReward(player, potion);
		if (replacement != null && !ReferenceEquals(replacement, potion) && PotionRewardSetter != null)
		{
			PotionRewardSetter.Invoke(reward, [replacement]);
			PackLog.Info("Hex068", $"potion reward swapped for player {player.NetId}: {potion.Id.Entry} -> {replacement.Id.Entry}");
		}
	}

	/// <summary>按原版 65/25/10 稀有度分布生成；新体系药水在同一稀有度内权重 ×2。</summary>
	internal static IEnumerable<PotionModel> CreateRandomPotionsWeighted(
		Player player,
		IEnumerable<PotionModel> options,
		int count,
		Rng rng)
	{
		List<PotionModel> remaining = options.ToList();
		List<PotionModel> result = [];
		for (int i = 0; i < count; i++)
		{
			float roll = rng.NextFloat();
			PotionRarity rarity = roll <= 0.1f ? PotionRarity.Rare : roll <= 0.35f ? PotionRarity.Uncommon : PotionRarity.Common;
			List<PotionModel> candidates = remaining.Where(potion => potion.Rarity == rarity).ToList();
			PotionModel? picked = PickWeightedPotion(player, candidates, rng);
			if (picked == null)
			{
				throw new InvalidOperationException($"No potion of rarity {rarity} was available for random generation.");
			}

			result.Add(picked);
			remaining.Remove(picked);
		}

		return result;
	}

	internal static PotionModel? PickWeightedPotion(Player player, IReadOnlyList<PotionModel> candidates, Rng rng)
	{
		if (candidates.Count == 0)
		{
			return null;
		}

		int totalWeight = 0;
		List<int> weights = new(candidates.Count);
		foreach (PotionModel potion in candidates)
		{
			int weight = RzdiyHex068Rules.IsGainedPotion(player, potion) ? 2 : 1;
			weights.Add(weight);
			totalWeight += weight;
		}

		if (totalWeight <= 0)
		{
			return rng.NextItem(candidates);
		}

		int roll = rng.NextInt(0, totalWeight);
		return candidates[RzdiyHex068Rules.SelectWeightedIndex(weights, roll)];
	}
}

[HarmonyPatch(typeof(PotionFactory), nameof(PotionFactory.GetPotionOptions))]
[PackPatch("rune.rzdiy-068.potion-options", "创造与匕首：药水池移除旧体系并加入新体系药水", Hexes = [typeof(RzdiyHex068Rune)])]
internal static class RzdiyHex068PotionOptionsPatch
{
	[HarmonyPostfix]
	private static void Postfix(Player player, ref IEnumerable<PotionModel> __result)
	{
		try
		{
			if (RzdiyHex068Rules.IsActive(player))
			{
				__result = RzdiyHex068PotionRules.AdjustOptions(player, __result);
			}
		}
		catch (Exception ex)
		{
			PackLog.Warn("Hex068", $"potion option adjustment failed: {ex.GetType().Name}: {ex.Message}");
		}
	}
}

[HarmonyPatch(typeof(PotionFactory), nameof(PotionFactory.CreateRandomPotionsOutOfCombat))]
[PackPatch("rune.rzdiy-068.potion-random-out", "创造与匕首：战斗外随机药水权重（新体系药水 ×2）", Hexes = [typeof(RzdiyHex068Rune)], CopiesVanillaLogic = true)]
internal static class RzdiyHex068PotionRandomOutPatch
{
	[HarmonyPrefix]
	[HarmonyPriority(Priority.Low)]
	private static bool Prefix(Player player, int count, Rng rng, IEnumerable<PotionModel>? blacklist, ref IEnumerable<PotionModel> __result)
	{
		if (!RzdiyHex068Rules.IsActive(player))
		{
			return true;
		}

		try
		{
			IEnumerable<PotionModel> options = PotionFactory.GetPotionOptions(player);
			if (blacklist != null)
			{
				options = options.Except(blacklist);
			}

			__result = RzdiyHex068PotionRules.CreateRandomPotionsWeighted(player, options, count, rng);
			return false;
		}
		catch (Exception ex)
		{
			PackLog.Warn("Hex068", $"potion random-out weighting failed; falling back to vanilla: {ex.GetType().Name}: {ex.Message}");
			return true;
		}
	}
}

[HarmonyPatch(typeof(PotionFactory), nameof(PotionFactory.CreateRandomPotionInCombat))]
[PackPatch("rune.rzdiy-068.potion-random-in", "创造与匕首：战斗内随机药水权重（新体系药水 ×2）", Hexes = [typeof(RzdiyHex068Rune)], CopiesVanillaLogic = true)]
internal static class RzdiyHex068PotionRandomInPatch
{
	[HarmonyPrefix]
	[HarmonyPriority(Priority.Low)]
	private static bool Prefix(Player player, Rng rng, IEnumerable<PotionModel>? blacklist, ref PotionModel __result)
	{
		if (!RzdiyHex068Rules.IsActive(player))
		{
			return true;
		}

		try
		{
			IEnumerable<PotionModel> options = PotionFactory.GetPotionOptions(player).Where(potion => potion.CanBeGeneratedInCombat);
			if (blacklist != null)
			{
				options = options.Except(blacklist);
			}

			__result = RzdiyHex068PotionRules.CreateRandomPotionsWeighted(player, options, 1, rng).First();
			return false;
		}
		catch (Exception ex)
		{
			PackLog.Warn("Hex068", $"potion random-in weighting failed; falling back to vanilla: {ex.GetType().Name}: {ex.Message}");
			return true;
		}
	}
}

[HarmonyPatch(typeof(SilentPotionPool), nameof(SilentPotionPool.GetUnlockedPotions))]
[PackPatch("rune.rzdiy-068.potion-pool-silent", "创造与匕首：猎人药水池移除毒药水并加入无色药水", Hexes = [typeof(RzdiyHex068Rune)])]
internal static class RzdiyHex068SilentPotionPoolPatch
{
	[HarmonyPostfix]
	private static void Postfix(UnlockState unlockState, ref IEnumerable<PotionModel> __result)
	{
		try
		{
			Player? player = RzdiyHex068PotionRules.FindPlayerByUnlockState(unlockState);
			if (player != null && RzdiyHex068Rules.IsActive(player))
			{
				__result = RzdiyHex068PotionRules.AdjustCharacterPool(player, __result);
			}
		}
		catch (Exception ex)
		{
			PackLog.Warn("Hex068", $"silent potion pool adjustment failed: {ex.GetType().Name}: {ex.Message}");
		}
	}
}

[HarmonyPatch(typeof(RegentPotionPool), nameof(RegentPotionPool.GetUnlockedPotions))]
[PackPatch("rune.rzdiy-068.potion-pool-regent", "创造与匕首：储君药水池移除辉星药水并加入小刀药水", Hexes = [typeof(RzdiyHex068Rune)])]
internal static class RzdiyHex068RegentPotionPoolPatch
{
	[HarmonyPostfix]
	private static void Postfix(UnlockState unlockState, ref IEnumerable<PotionModel> __result)
	{
		try
		{
			Player? player = RzdiyHex068PotionRules.FindPlayerByUnlockState(unlockState);
			if (player != null && RzdiyHex068Rules.IsActive(player))
			{
				__result = RzdiyHex068PotionRules.AdjustCharacterPool(player, __result);
			}
		}
		catch (Exception ex)
		{
			PackLog.Warn("Hex068", $"regent potion pool adjustment failed: {ex.GetType().Name}: {ex.Message}");
		}
	}
}

[HarmonyPatch(typeof(PotionReward), MethodType.Constructor, typeof(PotionModel), typeof(Player))]
[PackPatch("rune.rzdiy-068.potion-event-reward", "创造与匕首：事件/固定药水奖励中的旧体系药水替换", Hexes = [typeof(RzdiyHex068Rune)])]
internal static class RzdiyHex068PotionRewardCtorPatch
{
	[HarmonyPostfix]
	private static void Postfix(PotionReward __instance, PotionModel potion, Player player)
	{
		try
		{
			if (RzdiyHex068Rules.IsActive(player))
			{
				RzdiyHex068PotionRules.ApplyExplicitRewardReplacement(__instance, player, potion);
			}
		}
		catch (Exception ex)
		{
			PackLog.Warn("Hex068", $"potion reward replacement failed: {ex.GetType().Name}: {ex.Message}");
		}
	}
}
