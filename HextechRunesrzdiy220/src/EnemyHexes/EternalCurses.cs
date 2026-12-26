namespace HextechRunesrzdiy220;

/// <summary>敌方「痛苦永存」与「黑蜡烛」共用：玩家的诅咒牌视为拥有永恒。</summary>
/// <remarks>
/// 不再用 <c>AddKeyword</c> 直接改卡牌关键词：关键词不随卡牌存档，手动改的是各端本地状态，
/// 联机时一旦某端重读/重建了卡牌就会丢失，导致两端 Keywords 不同 → checksum 分歧（黑蜡烛联机不同步）。
/// 改为在读取关键词时按共享的敌方海克斯状态实时补上永恒：两端读同一份 RunState，结果天然一致，
/// 也不会被卡牌重建 / 存档 / 其它模组的关键词读写覆盖。
/// </remarks>
internal static class EternalCurses
{
	internal static bool IsActive(IRunState? runState)
	{
		return runState != null
			&& (EnemyHexState.IsActive<RzdiyHex125EnemyRune>(runState)
				|| EnemyHexState.IsActive<RzdiyHex126EnemyRune>(runState));
	}

	[HarmonyPatch(typeof(CardModel), nameof(CardModel.GetKeywordsWithSources), typeof(KeywordSources))]
	[PackPatch("enemy-hex.eternal-curses.keyword", "敌方海克斯：痛苦永存、黑蜡烛")]
	private static class EternalKeywordPatch
	{
		[HarmonyPostfix]
		private static void Postfix(CardModel __instance, ref IReadOnlySet<CardKeyword> __result)
		{
			if (__instance.Type != CardType.Curse
				|| __instance.IsCanonical
				|| __result.Contains(CardKeyword.Eternal)
				|| __instance.Owner is not { } owner
				|| !IsActive(owner.RunState))
			{
				return;
			}

			HashSet<CardKeyword> withEternal = new(__result) { CardKeyword.Eternal };
			__result = withEternal;
		}
	}
}
