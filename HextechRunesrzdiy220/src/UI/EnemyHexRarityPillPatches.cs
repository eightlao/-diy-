namespace HextechRunesrzdiy220;

/// <summary>
/// 选择界面里敌方海克斯那一行的稀有度标签，本体用的是玩家本次选项的稀有度，敌方海克斯稀有度不同时会显示错。
/// 创建这一行期间，把标签的稀有度换成该敌方海克斯登记的稀有度。
/// </summary>
internal static class EnemyHexRarityPillPatches
{
	private static string? _rarityKey;

	[HarmonyPatch]
	[PackPatch("ui.enemy-hex.preview-row", "敌方海克斯的稀有度显示", Optional = true)]
	private static class PreviewRowPatch
	{
		[HarmonyTargetMethod]
		private static MethodBase? TargetMethod() => HextechInternals.AddEnemyPreviewTextColumn;

		[HarmonyPrefix]
		private static void Prefix(object?[] __args)
		{
			_rarityKey = __args[1] is { } enemyHex
				? HextechInternals.GetMonsterHexRarity?.Invoke(null, [enemyHex])?.ToString()?.ToUpperInvariant()
				: null;
		}

		[HarmonyFinalizer]
		private static void Finalizer()
		{
			_rarityKey = null;
		}
	}

	[HarmonyPatch]
	[PackPatch("ui.enemy-hex.rarity-pill", "敌方海克斯的稀有度显示", Optional = true)]
	private static class RarityPillPatch
	{
		[HarmonyTargetMethod]
		private static MethodBase? TargetMethod() => HextechInternals.CreateRarityPillFromKey;

		[HarmonyPrefix]
		private static void Prefix(ref string rarityKey)
		{
			rarityKey = _rarityKey ?? rarityKey;
		}
	}
}
