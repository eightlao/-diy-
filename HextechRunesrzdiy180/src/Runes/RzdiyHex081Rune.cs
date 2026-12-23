namespace HextechRunesrzdiy180;

/// <summary>你现在可以获得其他角色的专属海克斯，立即随机获得一个同品级其他角色专属的海克斯</summary>
public sealed partial class RzdiyHex081Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		Flash();
		List<Type> candidates = RzdiyHexCrossCharacterSupport.GetOtherCharacterExclusiveTypes(Owner, HextechRarityTier.Silver);
		await RzdiyHexCrossCharacterSupport.ObtainRandomRunes(Owner, candidates, 1, "rzdiy-hex081");
	}

	// 「你现在可以获得其他角色的专属海克斯」：把 HextechRunes 的统一可用性入口 IsAvailableForPlayer
	// 在玩家持有 081/082/083 时，对其他角色专属符文放行。该入口是内部静态方法，只能动态解析补丁。
	// 边界：以 metadata 的 characterPool 或本批次「IsRoleAllowed 为唯一条件」的符文判定角色专属；
	// 其它非角色限制（例如牌组条件）不会被误放开。
	[HarmonyPatch]
	[PackPatch("rzdiy.cross-character.availability", "棱镜碎片/棱光残块/多彩结晶", Hexes = [typeof(RzdiyHex081Rune), typeof(RzdiyHex082Rune), typeof(RzdiyHex083Rune)])]
	private static class CrossCharacterAvailabilityPatch
	{
		[HarmonyTargetMethod]
		private static MethodBase? TargetMethod()
		{
			Type? catalog = typeof(HextechRelicBase).Assembly.GetType("HextechRunes.HextechCatalog");
			return catalog?.GetMethod("IsAvailableForPlayer", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, [typeof(RelicModel), typeof(Player)], null);
		}

		[HarmonyPostfix]
		private static void Postfix(RelicModel relic, Player player, ref bool __result)
		{
			try
			{
				if (__result || !RzdiyHexCrossCharacterSupport.HasUnlock(player))
				{
					return;
				}

				if (RzdiyHexCrossCharacterSupport.IsOtherCharacterExclusiveType(relic.GetType(), player))
				{
					__result = true;
				}
			}
			catch (Exception ex)
			{
				PackLog.Warn("RzdiyCrossCharacter", $"Availability postfix failed: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}
}
