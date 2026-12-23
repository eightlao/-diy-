using MegaCrit.Sts2.Core.Entities.Gold;

namespace HextechRunesrzdiy180;

/// <summary>「柠檬」（通用）：每次失去金币，最大生命加 1。</summary>
public sealed class RzdiyHex030Rune : PackHexRune
{
	private const decimal MaxHpPerGoldLoss = 1m;

	private async Task AfterGoldLostAsync(Task goldLoss)
	{
		await goldLoss;
		if (Owner.Creature.IsDead)
		{
			return;
		}

		Flash();
		await CreatureCmd.GainMaxHp(Owner.Creature, MaxHpPerGoldLoss);
	}

	/// <summary>原版没有“失去金币后”的 Hook，商店、事件和偷钱都经过这个命令。</summary>
	[HarmonyPatch(typeof(PlayerCmd), nameof(PlayerCmd.LoseGold), typeof(decimal), typeof(Player), typeof(GoldLossType))]
	[PackPatch("rune.rzdiy-030.gold-loss", "柠檬", Hexes = [typeof(RzdiyHex030Rune)])]
	private static class GoldLossPatch
	{
		[HarmonyPrefix]
		private static void Prefix(Player player, out int __state)
		{
			__state = player.Gold;
		}

		// 身上没有金币时命令照样会执行，按余额确认真的少了才算。
		[HarmonyPostfix]
		private static void Postfix(Player player, int __state, ref Task __result)
		{
			if (player.Gold < __state && player.GetRelic<RzdiyHex030Rune>() is { } rune)
			{
				__result = rune.AfterGoldLostAsync(__result);
			}
		}
	}
}
