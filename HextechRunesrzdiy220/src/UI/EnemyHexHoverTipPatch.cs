namespace HextechRunesrzdiy220;

/// <summary>
/// 本体会给每个外部敌方海克斯附上它登记的能力说明。本包敌方海克斯的能力只用来承载效果，没有可供玩家阅读的说明，
/// 因此悬浮提示只保留第一条主描述。
/// </summary>
[HarmonyPatch]
[PackPatch("ui.enemy-hex.hover-tips", "敌方海克斯的悬浮提示", Optional = true)]
internal static class EnemyHexHoverTipPatch
{
	[HarmonyTargetMethod]
	private static MethodBase? TargetMethod() => HextechInternals.GetEnemyHexHoverTips;

	[HarmonyPostfix]
	private static void Postfix(object[] __args, ref IEnumerable<IHoverTip> __result)
	{
		if (EnemyHexState.IsPackEnemyHex(Convert.ToInt32(__args[0])))
		{
			__result = __result.Take(1).ToList();
		}
	}
}
