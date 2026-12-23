using System.Collections.Generic;
using System.Linq;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Unlocks;

namespace HextechRunes;

/// <summary>
/// 009「一对手摇鼓」发的手摇鼓遗物不在官方 Hextech 的 UnlockState.Relics 加成清单里，
/// 打开「遗物展开/检视」时 NInspectRelicScreen 会落进未解锁分支（显示 locked_model、看不到内容）。
/// 这里只把本包这只 SharedRelicPool 遗物补进 UnlockState.Relics，并让 IsRelicSeen 永远为 true；
/// 不改官方任何源。其本体是 HextechRelicBase，仍被官方自然遗物池过滤器排除，不会漏进普通奖励池。
/// </summary>
[HarmonyPatch(typeof(UnlockState), nameof(UnlockState.Relics), MethodType.Getter)]
internal static class PackDamaruUnlockStatePatch
{
	[HarmonyPostfix]
	private static void Postfix(ref IEnumerable<RelicModel> __result)
	{
		try
		{
			RelicModel damaru = ModelDb.GetById<RelicModel>(ModelDb.GetId(typeof(RzdiyDamaruRelic)));
			__result = __result.Append(damaru).Distinct();
		}
		catch (Exception ex)
		{
			HextechLog.Warn("Rzdiy009Inspect", $"UnlockState relic append failed: {ex.GetType().Name}: {ex.Message}");
		}
	}
}

[HarmonyPatch(typeof(SaveManager), nameof(SaveManager.IsRelicSeen), typeof(RelicModel))]
internal static class PackDamaruSeenPatch
{
	[HarmonyPostfix]
	private static void Postfix(RelicModel relic, ref bool __result)
	{
		if (relic is RzdiyDamaruRelic) __result = true;
	}
}


/// <summary>
/// 第二层保险：即使 UnlockState.Relics 的 postfix 未进入某个 NInspectRelicScreen 实例的缓存，
/// 也在显示前把本包手摇鼓的 canonical 放进该屏幕自己的 _allUnlockedRelics，避免落进 LOCKED_TITLE/未解锁分支。
/// </summary>
[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Nodes.Screens.InspectScreens.NInspectRelicScreen), "UpdateRelicDisplay")]
internal static class PackDamaruInspectDisplayPatch
{
	private static readonly FieldInfo? AllUnlockedRelicsField = typeof(MegaCrit.Sts2.Core.Nodes.Screens.InspectScreens.NInspectRelicScreen)
		.GetField("_allUnlockedRelics", BindingFlags.Instance | BindingFlags.NonPublic);

	[HarmonyPrefix]
	private static void Prefix(MegaCrit.Sts2.Core.Nodes.Screens.InspectScreens.NInspectRelicScreen __instance)
	{
		try
		{
			if (AllUnlockedRelicsField?.GetValue(__instance) is HashSet<RelicModel> unlocked)
			{
				RelicModel damaru = ModelDb.GetById<RelicModel>(ModelDb.GetId(typeof(RzdiyDamaruRelic)));
				unlocked.Add(damaru);
			}
		}
		catch (Exception ex)
		{
			HextechLog.Warn("Rzdiy009Inspect", $"UpdateRelicDisplay prefix failed: {ex.GetType().Name}: {ex.Message}");
		}
	}
}
