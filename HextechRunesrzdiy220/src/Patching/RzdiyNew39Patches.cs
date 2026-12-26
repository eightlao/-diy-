namespace HextechRunesrzdiy220;

/// <summary>新 39 个海克斯需要的 Harmony 补丁：关键词/标签实时读取、肉盾死后保留。</summary>
internal static class RzdiyNew39Patches
{
	[HarmonyPatch(typeof(CardModel), nameof(CardModel.GetKeywordsWithSources), typeof(KeywordSources))]
	[PackPatch("rune.rzdiy-154-155.keywords", "升级：彼岸咆哮获得消耗；升级：轰击获得虚无")]
	private static class KeywordPatch
	{
		[HarmonyPostfix]
		private static void Postfix(CardModel __instance, ref IReadOnlySet<CardKeyword> __result)
		{
			if (__instance.IsCanonical || __instance.Owner is not { } owner)
			{
				return;
			}

			CardKeyword? added = null;
			if (__instance is HowlFromBeyond && owner.Relics.Any(static relic => relic is RzdiyHex154Rune))
			{
				added = CardKeyword.Exhaust;
			}
			else if (__instance is Bombardment && owner.Relics.Any(static relic => relic is RzdiyHex155Rune))
			{
				added = CardKeyword.Ethereal;
			}

			if (added is not { } keyword || __result.Contains(keyword))
			{
				return;
			}

			HashSet<CardKeyword> withKeyword = new(__result) { keyword };
			__result = withKeyword;
		}
	}

	[HarmonyPatch(typeof(CardModel), nameof(CardModel.Tags), MethodType.Getter)]
	[PackPatch("rune.rzdiy-161.tags", "升级：完美打击：你的所有牌都视为打击")]
	private static class StrikeTagPatch
	{
		[HarmonyPostfix]
		private static void Postfix(CardModel __instance, ref IEnumerable<CardTag> __result)
		{
			if (__instance.IsCanonical
				|| __instance.Owner is not { } owner
				|| !owner.Relics.Any(static relic => relic is RzdiyHex161Rune)
				|| __result.Contains(CardTag.Strike))
			{
				return;
			}

			__result = __result.Append(CardTag.Strike).ToArray();
		}
	}

	[HarmonyPatch(typeof(TankPower), nameof(TankPower.AfterRemoved))]
	[PackPatch("rune.rzdiy-162.tank-after-death", "鞭尸（升级：肉盾）：肉盾在死后依然生效")]
	private static class TankAfterRemovedPatch
	{
		[HarmonyPrefix]
		private static bool Prefix(Creature oldOwner)
		{
			return oldOwner.Player is not { } player
				|| !player.Relics.Any(static relic => relic is RzdiyHex162Rune);
		}
	}
}
