using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunesrzdiy220;

/// <summary>
/// 创造与匕首（068）：储君移除辉星体系后，达弗的尘封魔典不再出现或获得。
/// 尘封魔典会从储君先古牌里选牌，而辉星先古牌（封印王座、流星雨）已被 068 移除，因此持有 068 的储君不应再拿到它。
/// 覆盖达弗事件本身，以及瓦库的收藏/宝藏发掘/巨型产业/涅奥的遗产/古玩店等走 AncientRelicSetup 的发放路径。
/// </summary>
internal static class RzdiyHex068DustyTomeCompat
{
	internal static bool ShouldHideDustyTome(Player? player)
	{
		return player != null && RzdiyHex068Rules.BlocksDustyTome(player);
	}
}

[HarmonyPatch]
[PackPatch("rune.rzdiy-068.dusty-tome-darv", "创造与匕首：储君持有 068 时达弗不再提供尘封魔典", Hexes = [typeof(RzdiyHex068Rune)])]
internal static class RzdiyHex068DustyTomeDarvPatch
{
	[HarmonyTargetMethod]
	private static MethodBase? TargetMethod() => PackReflection.Method(typeof(Darv), "GenerateInitialOptions", Type.EmptyTypes);

	[HarmonyPostfix]
	private static void Postfix(Darv __instance, ref IReadOnlyList<EventOption> __result)
	{
		try
		{
			if (__result == null || !RzdiyHex068DustyTomeCompat.ShouldHideDustyTome(__instance.Owner))
			{
				return;
			}

			List<EventOption> filtered = __result.Where(option => option.Relic is not DustyTome).ToList();
			if (filtered.Count != __result.Count)
			{
				PackLog.Info("Hex068", $"Darv Dusty Tome option removed for player {__instance.Owner?.NetId}");
				__result = filtered;
			}
		}
		catch (Exception ex)
		{
			PackLog.Warn("Hex068", $"Darv Dusty Tome filter failed: {ex.GetType().Name}: {ex.Message}");
		}
	}
}

[HarmonyPatch(typeof(DustyTome), nameof(DustyTome.SetupForPlayer))]
[PackPatch("rune.rzdiy-068.dusty-tome-setup", "创造与匕首：储君持有 068 时不为尘封魔典选辉星先古牌", Hexes = [typeof(RzdiyHex068Rune)])]
internal static class RzdiyHex068DustyTomeSetupPatch
{
	[HarmonyPrefix]
	[HarmonyPriority(Priority.Low)]
	private static bool Prefix(Player player)
	{
		if (!RzdiyHex068Rules.BlocksDustyTome(player))
		{
			return true;
		}

		PackLog.Info("Hex068", $"skipped Dusty Tome setup for Regent with 068: player={player.NetId}");
		return false;
	}
}

[HarmonyPatch(typeof(DustyTome), nameof(DustyTome.AfterObtained))]
[PackPatch("rune.rzdiy-068.dusty-tome-obtain", "创造与匕首：储君持有 068 时不结算尘封魔典", Hexes = [typeof(RzdiyHex068Rune)])]
internal static class RzdiyHex068DustyTomeObtainPatch
{
	[HarmonyPrefix]
	[HarmonyPriority(Priority.Low)]
	private static bool Prefix(DustyTome __instance, ref Task __result)
	{
		try
		{
			if (!RzdiyHex068Rules.BlocksDustyTome(__instance.Owner))
			{
				return true;
			}

			PackLog.Info("Hex068", $"skipped Dusty Tome effect for Regent with 068: player={__instance.Owner.NetId}");
			__result = Task.CompletedTask;
			return false;
		}
		catch (Exception ex)
		{
			PackLog.Warn("Hex068", $"Dusty Tome obtain guard failed: {ex.GetType().Name}: {ex.Message}");
			return true;
		}
	}
}
