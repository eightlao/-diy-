namespace HextechRunesrzdiy220;

/// <summary>「棱镜碎片」（通用，白银）：可以获得其他角色的专属海克斯；拾起时随机获得一个其他角色专属的白银海克斯。</summary>
public sealed class RzdiyHex081Rune : PackHexRune
{
	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		Flash();
		await CrossCharacterHexes.ObtainRandomAsync(
			Owner,
			CrossCharacterHexes.GetOtherCharacterExclusive(Owner, HextechRarityTier.Silver),
			1,
			"rzdiy-hex081");
	}
}

/// <summary>
/// 棱镜碎片、棱光残块、多彩结晶共用：持有任意一个时，其他角色的专属海克斯也能进入候选。
/// 只放行“因为角色不符”而不可用的海克斯，牌组、幕次等其他条件不受影响。
/// </summary>
[HarmonyPatch]
[PackPatch("shared.cross-character-availability", "棱镜碎片、棱光残块、多彩结晶", Hexes = [typeof(RzdiyHex081Rune), typeof(RzdiyHex082Rune), typeof(RzdiyHex083Rune)])]
internal static class CrossCharacterAvailabilityPatch
{
	[HarmonyTargetMethod]
	private static MethodBase? TargetMethod() => HextechInternals.IsAvailableForPlayer;

	[HarmonyPostfix]
	private static void Postfix(RelicModel relic, Player player, ref bool __result)
	{
		if (__result
			|| !CrossCharacterHexes.HasUnlock(player)
			|| !CrossCharacterHexes.IsOtherCharacterExclusive(relic.GetType(), player))
		{
			return;
		}

		// 跨角色解锁只放行「角色不符」；本包符文的牌组/幕次/联机条件、本体升级符文的牌组条件仍要满足。
		__result = CrossCharacterHexes.MeetsNonCharacterRequirements(relic, player);
	}
}
