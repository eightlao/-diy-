using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace HextechRunesrzdiy180;

// 113 融之锤移除 SMITH、114 咖啡杯移除 HEAL；两者同时拥有时 BeginRestSite 后 options.Count==0。
// 原版 completionTaskSource 只在「选完一个选项使列表归零」时 SetResult；0 初始选项永远不完成，
// RestSiteRoom.Exit 的 await AfterAllRestSitesCompleted() 就永远等下去 → 火堆卡死。
// 这里给 BeginRestSite 加 postfix：任何玩家初始 0 选项立即完成其 completionTaskSource；
// 再用 NRestSiteRoom._Ready postfix 调 ShowProceedButton（Options==0 时），保证可正常离开火堆。
[HarmonyPatch(typeof(RestSiteSynchronizer), nameof(RestSiteSynchronizer.BeginRestSite))]
internal static class RzdiyHex113114RestSiteCompletionPatch
{
	[HarmonyPostfix]
	private static void Postfix(RestSiteSynchronizer __instance)
	{
		try
		{
			FieldInfo? restSitesField = typeof(RestSiteSynchronizer).GetField("_restSites", BindingFlags.Instance | BindingFlags.NonPublic);
			if (restSitesField?.GetValue(__instance) is not System.Collections.IEnumerable restSites)
			{
				return;
			}

			foreach (object restSite in restSites)
			{
				Type siteType = restSite.GetType();
				FieldInfo? optionsField = siteType.GetField("options", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				if (optionsField?.GetValue(restSite) is not System.Collections.ICollection options || options.Count != 0)
				{
					continue;
				}

				FieldInfo? completionField = siteType.GetField("completionTaskSource", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				object? completion = completionField?.GetValue(restSite);
				MethodInfo? trySetResult = completion?.GetType().GetMethod("TrySetResult", BindingFlags.Instance | BindingFlags.Public, null, Type.EmptyTypes, null);
				if (trySetResult != null)
				{
					trySetResult.Invoke(completion, null);
					PackLog.Info("Rzdiy113114", "Rest site started with 0 options (融合之锤+咖啡杯); completed completionTaskSource so exiting will not hang.");
				}
			}
		}
		catch (Exception ex)
		{
			PackLog.Warn("Rzdiy113114", $"Rest site zero-option completion patch failed: {ex.GetType().Name}: {ex.Message}");
		}
	}
}

[HarmonyPatch(typeof(NRestSiteRoom), nameof(NRestSiteRoom._Ready))]
internal static class RzdiyHex113114RestSiteProceedPatch
{
	[HarmonyPostfix]
	private static void Postfix(NRestSiteRoom __instance)
	{
		try
		{
			if (__instance.Options.Count == 0)
			{
				MethodInfo? showProceed = typeof(NRestSiteRoom).GetMethod("ShowProceedButton", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				showProceed?.Invoke(__instance, null);
			}
		}
		catch (Exception ex)
		{
			PackLog.Warn("Rzdiy113114", $"Rest site zero-option proceed patch failed: {ex.GetType().Name}: {ex.Message}");
		}
	}
}
