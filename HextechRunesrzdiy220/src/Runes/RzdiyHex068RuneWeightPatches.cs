using System.Reflection;

namespace HextechRunesrzdiy220;

/// <summary>创造与匕首（068）新体系海克斯权重 ×2：普通三选一与重随共用本体权重表，这里只放大新体系项。</summary>
internal static class RzdiyHex068RuneWeightContext
{
	[ThreadStatic]
	private static Player? _current;

	internal static Player? Current => _current;

	internal static Player? Push(Player? player)
	{
		Player? previous = _current;
		_current = player;
		return previous;
	}

	internal static void Pop(Player? previous) => _current = previous;
}

internal static class RzdiyHex068RuneWeights
{
	/// <summary>放大新体系海克斯权重并同步调整总权重；返回实际放大的项数。</summary>
	internal static int ApplyGainedMultiplier(Player player, IReadOnlyList<RelicModel> pool, List<int> weights, ref int totalWeight)
	{
		if (!RzdiyHex068Rules.IsActive(player) || weights.Count != pool.Count)
		{
			return 0;
		}

		int boosted = 0;
		for (int i = 0; i < weights.Count; i++)
		{
			int multiplier = RzdiyHex068Rules.GetRuneWeightMultiplier(player, pool[i]);
			if (multiplier <= 1)
			{
				continue;
			}

			int oldWeight = weights[i];
			int newWeight = checked(oldWeight * multiplier);
			weights[i] = newWeight;
			totalWeight = checked(totalWeight + newWeight - oldWeight);
			boosted++;
		}

		return boosted;
	}
}

// 首抽：单机与稳定哈希两条路都先设置玩家上下文，BuildSelectionWeights 的 postfix 才会生效。
[HarmonyPatch]
[PackPatch("rune.rzdiy-068.rune-weight-initial", "创造与匕首：新体系海克斯权重 ×2", Hexes = [typeof(RzdiyHex068Rune)])]
internal static class RzdiyHex068RuneWeightInitialPatch
{
	[HarmonyTargetMethod]
	private static MethodBase? TargetMethod() => HextechInternals.BuildSelectableRunesForRarityMethod;

	[HarmonyPrefix]
	private static void Prefix(Player player, out Player? __state)
	{
		__state = RzdiyHex068RuneWeightContext.Push(player);
	}

	[HarmonyPostfix]
	private static void Postfix(Player? __state)
	{
		RzdiyHex068RuneWeightContext.Pop(__state);
	}
}

[HarmonyPatch]
[PackPatch("rune.rzdiy-068.rune-weight-stable", "创造与匕首：新体系海克斯权重 ×2（稳定/联机）", Hexes = [typeof(RzdiyHex068Rune)])]
internal static class RzdiyHex068RuneWeightStablePatch
{
	[HarmonyTargetMethod]
	private static MethodBase? TargetMethod() => HextechInternals.BuildStableSelectableRunesForRarityMethod;

	[HarmonyPrefix]
	private static void Prefix(Player player, out Player? __state)
	{
		__state = RzdiyHex068RuneWeightContext.Push(player);
	}

	[HarmonyPostfix]
	private static void Postfix(Player? __state)
	{
		RzdiyHex068RuneWeightContext.Pop(__state);
	}
}

[HarmonyPatch]
[PackPatch("rune.rzdiy-068.rune-weight-reroll", "创造与匕首：新体系海克斯权重 ×2（重随）", Hexes = [typeof(RzdiyHex068Rune)])]
internal static class RzdiyHex068RuneWeightRerollPatch
{
	[HarmonyTargetMethod]
	private static MethodBase? TargetMethod() => HextechInternals.RerollSingleOptionMethod;

	[HarmonyPrefix]
	private static void Prefix(Player player, out Player? __state)
	{
		__state = RzdiyHex068RuneWeightContext.Push(player);
	}

	[HarmonyPostfix]
	private static void Postfix(Player? __state)
	{
		RzdiyHex068RuneWeightContext.Pop(__state);
	}
}

[HarmonyPatch]
[PackPatch("rune.rzdiy-068.rune-weight-selection", "创造与匕首：新体系海克斯权重 ×2（权重表）", Hexes = [typeof(RzdiyHex068Rune)])]
internal static class RzdiyHex068RuneSelectionWeightPatch
{
	[HarmonyTargetMethod]
	private static MethodBase? TargetMethod() => HextechInternals.BuildSelectionWeightsMethod;

	[HarmonyPostfix]
	private static void Postfix(IReadOnlyList<RelicModel> pool, ref List<int> __result, ref int totalWeight)
	{
		try
		{
			Player? player = RzdiyHex068RuneWeightContext.Current;
			if (player == null || __result == null || !RzdiyHex068Rules.IsActive(player) || __result.Count != pool.Count)
			{
				return;
			}

			int boosted = RzdiyHex068RuneWeights.ApplyGainedMultiplier(player, pool, __result, ref totalWeight);
			if (boosted > 0)
			{
				PackLog.Info("Hex068", $"rune weights boosted for player {player.NetId}: pool={pool.Count} gained={boosted} total={totalWeight}");
			}
		}
		catch (Exception ex)
		{
			PackLog.Warn("Hex068", $"rune weight boost skipped: {ex.GetType().Name}: {ex.Message}");
		}
	}
}
