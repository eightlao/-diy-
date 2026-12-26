using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Unlocks;

namespace HextechRunesrzdiy220;

/// <summary>
/// 「一对手摇鼓」发放的手摇鼓不在自然遗物池里（只能由海克斯获得），原版会把它当成未解锁，
/// 遗物检视界面显示“未解锁”而看不到内容。这里把它计入已解锁、已发现。
/// </summary>
internal static class DamaruCollectionPatches
{
	[HarmonyPatch(typeof(UnlockState), nameof(UnlockState.Relics), MethodType.Getter)]
	[PackPatch("ui.damaru.unlocked", "手摇鼓的遗物检视", Hexes = [typeof(RzdiyHex009Rune)], Optional = true)]
	private static class UnlockedRelicsPatch
	{
		[HarmonyPostfix]
		private static void Postfix(ref IEnumerable<RelicModel> __result)
		{
			__result = __result.Append(ModelDb.Relic<RzdiyDamaruRelic>()).Distinct();
		}
	}

	[HarmonyPatch(typeof(SaveManager), nameof(SaveManager.IsRelicSeen), typeof(RelicModel))]
	[PackPatch("ui.damaru.seen", "手摇鼓的遗物检视", Hexes = [typeof(RzdiyHex009Rune)], Optional = true)]
	private static class RelicSeenPatch
	{
		[HarmonyPostfix]
		private static void Postfix(RelicModel relic, ref bool __result)
		{
			__result = __result || relic is RzdiyDamaruRelic;
		}
	}
}
