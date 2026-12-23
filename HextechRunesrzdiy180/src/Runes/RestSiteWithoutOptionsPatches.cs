using MegaCrit.Sts2.Core.Nodes.Rooms;
using System.Collections;

namespace HextechRunesrzdiy180;

/// <summary>
/// 「融合之锤」去掉锻造、「咖啡杯」去掉休息，同时持有时休息处可能一个选项都没有。
/// 原版只在选完最后一个选项时才算结束，没有选项就永远等下去、也不显示前进按钮。这里让没有选项的休息处可以直接离开。
/// </summary>
internal static class RestSiteWithoutOptionsPatches
{
	/// <summary>一开始就没有选项的玩家，直接视为已完成。</summary>
	[HarmonyPatch(typeof(RestSiteSynchronizer), nameof(RestSiteSynchronizer.BeginRestSite))]
	[PackPatch("shared.empty-rest-site.completion", "融合之锤、咖啡杯", Hexes = [typeof(RzdiyHex113Rune), typeof(RzdiyHex114Rune)])]
	private static class CompletionPatch
	{
		[HarmonyPostfix]
		private static void Postfix(RestSiteSynchronizer __instance)
		{
			if (VanillaMembers.RestSites?.GetValue(__instance) is not IEnumerable restSites)
			{
				return;
			}

			foreach (object restSite in restSites)
			{
				if (VanillaMembers.PlayerRestSiteOptions?.GetValue(restSite) is ICollection { Count: 0 })
				{
					(VanillaMembers.PlayerRestSiteCompletion?.GetValue(restSite) as TaskCompletionSource)?.TrySetResult();
				}
			}
		}
	}

	[HarmonyPatch(typeof(NRestSiteRoom), nameof(NRestSiteRoom._Ready))]
	[PackPatch("shared.empty-rest-site.proceed", "融合之锤、咖啡杯", Hexes = [typeof(RzdiyHex113Rune), typeof(RzdiyHex114Rune)])]
	private static class ProceedPatch
	{
		[HarmonyPostfix]
		private static void Postfix(NRestSiteRoom __instance)
		{
			if (__instance.Options.Count == 0)
			{
				VanillaMembers.ShowRestSiteProceedButton?.Invoke(__instance, null);
			}
		}
	}
}
