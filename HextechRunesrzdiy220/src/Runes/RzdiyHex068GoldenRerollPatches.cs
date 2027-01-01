using System.Reflection;
using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Hooks;

namespace HextechRunesrzdiy220;

internal sealed record RzdiyHex068GoldenSessionContext(
	RunState RunState,
	Player Player,
	int ActIndex,
	int ChoiceOrdinal,
	HextechRarityTier Rarity,
	bool HasUpgradedCandidates,
	int ActivationPercent);

/// <summary>
/// 创造与匕首（068）的特殊金色刷新：普通金色刷新判定失败后，额外检测一次。
/// 普通概率仍为 G（原版判定原样保留）；特殊概率 S = min(2G, 100-G)，总概率 G+S 不超过 100%。
/// 特殊刷新升级到下一稀有度，且重随候选只保留 068 换来的新体系海克斯。
/// </summary>
internal static class RzdiyHex068SpecialGolden
{
	private static readonly Type? SessionType = typeof(HextechRunesApi).Assembly.GetType("HextechRunes.HextechGoldenRerollSession");
	private static readonly Type? CoordinatorType = typeof(HextechRunesApi).Assembly.GetType("HextechRunes.HextechRuneSelectionCoordinator");

	internal static readonly MethodInfo? SessionCreateMethod = SessionType == null ? null : PackReflection.MethodByArity(SessionType, "Create", 7);
	internal static readonly ConstructorInfo? SessionConstructor = SessionType == null ? null : AccessTools.Constructor(SessionType, [typeof(bool), typeof(bool), typeof(HextechRarityTier)]);
	internal static readonly MethodInfo? GetGoldenRerollOverrideMethod = CoordinatorType == null ? null : PackReflection.MethodByArity(CoordinatorType, "GetGoldenRerollOverride", 1);
	internal static readonly MethodInfo? IsActiveSetter = SessionType == null ? null : PackReflection.Setter(SessionType, "IsActive");

	private static readonly ConditionalWeakTable<object, SpecialMarker> SpecialSessions = new();
	private static readonly object Gate = new();

	[ThreadStatic]
	private static RzdiyHex068GoldenSessionContext? _createContext;

	[ThreadStatic]
	private static bool _specialRerollActive;

	private sealed class SpecialMarker;

	internal static RzdiyHex068GoldenSessionContext? PushCreateContext(RzdiyHex068GoldenSessionContext context)
	{
		RzdiyHex068GoldenSessionContext? previous = _createContext;
		_createContext = context;
		return previous;
	}

	internal static void PopCreateContext(RzdiyHex068GoldenSessionContext? previous) => _createContext = previous;

	internal static bool IsSpecialSession(object? session)
	{
		return session != null && SpecialSessions.TryGetValue(session, out _);
	}

	internal static bool IsSpecialRerollActive => _specialRerollActive;

	internal static void SetCurrentRerollSession(object? session) => _specialRerollActive = IsSpecialSession(session);

	internal static void ClearCurrentReroll() => _specialRerollActive = false;

	/// <summary>新体系在目标稀有度的可选海克斯（含当前选池的配置/拥有/互斥过滤）。</summary>
	internal static List<RelicModel> GetGainedUpgradedCandidates(Player player, HextechRarityTier upgradedRarity, RunState runState)
	{
		if (RzdiyHex068Rules.TryGetExchange(player) is not { } exchange)
		{
			return [];
		}

		List<RelicModel> pool = HextechInternals.BuildSelectableRunePool?.Invoke(player, upgradedRarity, runState, null) ?? [];
		return pool.Where(relic => exchange.Gained.Includes(relic)).ToList();
	}

	internal static bool TryActivateOnSession(object session, bool canActivate, bool isActive, HextechRarityTier upgradedRarity)
	{
		RzdiyHex068GoldenSessionContext? context = _createContext;
		if (context == null || !canActivate || isActive || !RzdiyHex068Rules.IsActive(context.Player))
		{
			return false;
		}

		if (!RzdiyHex068Rules.IsSpecialGoldenRerollEligibleRarity(context.Rarity))
		{
			return false;
		}

		List<RelicModel> gainedCandidates = GetGainedUpgradedCandidates(context.Player, upgradedRarity, context.RunState);
		if (gainedCandidates.Count == 0)
		{
			return false;
		}

		int goldenPercent = RzdiyHex068Rules.ClampGoldenRerollPercent(context.ActivationPercent);
		int specialPercent = RzdiyHex068Rules.GetSpecialGoldenChancePercent(goldenPercent);
		int denominator = RzdiyHex068Rules.GetSpecialGoldenRollDenominator(goldenPercent);
		if (specialPercent <= 0 || denominator <= 0)
		{
			return false;
		}

		int roll = HextechStableRandom.Index(
			context.RunState,
			denominator,
			"rdiy-068-special-golden-reroll",
			"v1",
			"act",
			context.ActIndex.ToString(),
			"choice",
			context.ChoiceOrdinal.ToString(),
			"player",
			HextechStableRandom.PlayerKey(context.Player));
		if (!RzdiyHex068Rules.ShouldActivateSpecialGoldenReroll(goldenPercent, roll))
		{
			return false;
		}

		if (IsActiveSetter == null)
		{
			return false;
		}

		IsActiveSetter.Invoke(session, [true]);
		lock (Gate)
		{
			SpecialSessions.GetValue(session, static _ => new SpecialMarker());
		}

		PackLog.Info("Hex068", $"special golden reroll active: act={context.ActIndex} choice={context.ChoiceOrdinal} player={context.Player.NetId} rarity={context.Rarity} upgraded={upgradedRarity} golden={goldenPercent}% special={specialPercent}% roll={roll}/{denominator} candidates={gainedCandidates.Count}");
		return true;
	}
}

[HarmonyPatch]
[PackPatch("rune.rzdiy-068.golden-session-context", "创造与匕首：特殊金色刷新上下文", Hexes = [typeof(RzdiyHex068Rune)])]
internal static class RzdiyHex068GoldenSessionCreateContextPatch
{
	[HarmonyTargetMethod]
	private static MethodBase? TargetMethod() => RzdiyHex068SpecialGolden.SessionCreateMethod;

	[HarmonyPrefix]
	private static void Prefix(
		RunState runState,
		Player player,
		int actIndex,
		int choiceOrdinal,
		HextechRarityTier rarity,
		bool hasUpgradedCandidates,
		int activationPercent,
		out RzdiyHex068GoldenSessionContext? __state)
	{
		__state = RzdiyHex068SpecialGolden.PushCreateContext(new RzdiyHex068GoldenSessionContext(
			runState, player, actIndex, choiceOrdinal, rarity, hasUpgradedCandidates, activationPercent));
	}

	[HarmonyPostfix]
	private static void Postfix(RzdiyHex068GoldenSessionContext? __state)
	{
		RzdiyHex068SpecialGolden.PopCreateContext(__state);
	}
}

[HarmonyPatch]
[PackPatch("rune.rzdiy-068.golden-session-activate", "创造与匕首：特殊金色刷新触发", Hexes = [typeof(RzdiyHex068Rune)])]
internal static class RzdiyHex068GoldenSessionCtorPatch
{
	[HarmonyTargetMethod]
	private static MethodBase? TargetMethod() => RzdiyHex068SpecialGolden.SessionConstructor;

	[HarmonyPostfix]
	private static void Postfix(object __instance, bool canActivate, bool isActive, HextechRarityTier upgradedRarity)
	{
		try
		{
			RzdiyHex068SpecialGolden.TryActivateOnSession(__instance, canActivate, isActive, upgradedRarity);
		}
		catch (Exception ex)
		{
			PackLog.Warn("Hex068", $"special golden activation skipped: {ex.GetType().Name}: {ex.Message}");
		}
	}
}

[HarmonyPatch]
[PackPatch("rune.rzdiy-068.golden-reroll-flag", "创造与匕首：特殊金色刷新重随标记", Hexes = [typeof(RzdiyHex068Rune)])]
internal static class RzdiyHex068GoldenRerollFlagPatch
{
	[HarmonyTargetMethod]
	private static MethodBase? TargetMethod() => RzdiyHex068SpecialGolden.GetGoldenRerollOverrideMethod;

	[HarmonyPostfix]
	private static void Postfix(object[] __args)
	{
		try
		{
			RzdiyHex068SpecialGolden.SetCurrentRerollSession(__args.Length > 0 ? __args[0] : null);
		}
		catch (Exception ex)
		{
			RzdiyHex068SpecialGolden.ClearCurrentReroll();
			PackLog.Warn("Hex068", $"special golden reroll flag failed: {ex.GetType().Name}: {ex.Message}");
		}
	}
}

[HarmonyPatch]
[PackPatch("rune.rzdiy-068.golden-candidates", "创造与匕首：特殊金色刷新只出新体系海克斯", Hexes = [typeof(RzdiyHex068Rune)])]
internal static class RzdiyHex068GoldenCandidatesPatch
{
	[HarmonyTargetMethod]
	private static MethodBase? TargetMethod() => HextechInternals.BuildRerollCandidatesMethod;

	[HarmonyPostfix]
	private static void Postfix(Player player, ref List<RelicModel> __result)
	{
		try
		{
			if (!RzdiyHex068SpecialGolden.IsSpecialRerollActive || __result == null || !RzdiyHex068Rules.IsActive(player))
			{
				return;
			}

			RzdiyHex068Exchange? exchange = RzdiyHex068Rules.TryGetExchange(player);
			if (exchange == null)
			{
				return;
			}

			List<RelicModel> filtered = __result.Where(relic => exchange.Gained.Includes(relic)).ToList();
			PackLog.Info("Hex068", $"special golden reroll candidates: player={player.NetId} before={__result.Count} after={filtered.Count}");
			__result = filtered;
		}
		catch (Exception ex)
		{
			PackLog.Warn("Hex068", $"special golden candidate filter failed: {ex.GetType().Name}: {ex.Message}");
		}
	}
}

[HarmonyPatch]
[PackPatch("rune.rzdiy-068.golden-reroll-clear", "创造与匕首：特殊金色刷新标记清理", Hexes = [typeof(RzdiyHex068Rune)])]
internal static class RzdiyHex068GoldenRerollClearPatch
{
	[HarmonyTargetMethod]
	private static MethodBase? TargetMethod() => HextechInternals.RerollSingleOptionMethod;

	[HarmonyPostfix]
	private static void Postfix()
	{
		RzdiyHex068SpecialGolden.ClearCurrentReroll();
	}
}
