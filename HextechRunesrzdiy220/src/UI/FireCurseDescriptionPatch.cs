using MegaCrit.Sts2.Core.Localization;

namespace HextechRunesrzdiy220;

/// <summary>火堆诅咒开关开启时，把敌我诅咒项链的描述切换为「火堆/休息处以外不可见」版本（11 语各有一份）。</summary>
[HarmonyPatch(typeof(LocString), nameof(LocString.GetRawText))]
[PackPatch("shared.fire-curse.description", "火堆诅咒：诅咒项链描述文本", Optional = true)]
internal static class FireCurseDescriptionPatch
{
	private static readonly IReadOnlyDictionary<string, string> AlternateKeys = new Dictionary<string, string>(StringComparer.Ordinal)
	{
		["RZDIY_HEX117_RUNE.description"] = "RZDIY_HEX117_RUNE.description_fire_curse",
		["RZDIY_HEX169_ENEMY_RUNE.description"] = "RZDIY_HEX169_ENEMY_RUNE.description_fire_curse",
		["RZDIY_HEX169_ENEMY_RUNE.enemyDescription"] = "rzdiyHex169EnemyRune.enemyDescription_fire_curse",
		["rzdiyHex169EnemyRune.enemyDescription"] = "rzdiyHex169EnemyRune.enemyDescription_fire_curse",
	};

	[HarmonyPostfix]
	private static void Postfix(LocString __instance, ref string __result)
	{
		if (!FireCurseSettings.Enabled || !string.Equals(__instance.LocTable, "relics", StringComparison.Ordinal))
		{
			return;
		}

		if (!AlternateKeys.TryGetValue(__instance.LocEntryKey, out string? alternateKey))
		{
			return;
		}

		try
		{
			if (LocString.Exists("relics", alternateKey))
			{
				__result = new LocString("relics", alternateKey).GetRawText();
			}
		}
		catch (Exception ex)
		{
			PackLog.Warn("FireCurse", $"description override failed for {__instance.LocEntryKey}: {ex.GetType().Name}: {ex.Message}");
		}
	}
}
