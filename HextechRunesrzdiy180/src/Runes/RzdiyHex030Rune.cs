namespace HextechRunesrzdiy180;

/// <summary>每当你失去金币时，获得一点最大生命上限</summary>
public sealed partial class RzdiyHex030Rune : RzdiyHexBatchRune
{
	private const decimal MaxHpPerGoldLoss = 1m;

	protected override bool IsRoleAllowed(Player player) => true;

	internal async Task GrantMaxHpForGoldLossAsync()
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		Flash();
		await CreatureCmd.GainMaxHp(Owner.Creature, MaxHpPerGoldLoss);
	}

	// 原版没有“失去金币后”的模型 Hook：PlayerCmd.LoseGold 是商店/事件/偷钱等扣金币的统一入口。
	// 用余额差额确认确实扣掉了金币（扣款被 0 下限截断、并没有真的失去时不触发）；每次失去事件获得 1 点最大生命。
	[HarmonyPatch(typeof(PlayerCmd), nameof(PlayerCmd.LoseGold))]
	private static class LoseGoldGrantsMaxHpPatch
	{
		[HarmonyPrefix]
		private static void Prefix(Player player, out int __state)
		{
			__state = player.Gold;
		}

		[HarmonyPostfix]
		private static void Postfix(Player player, int __state, ref Task __result)
		{
			if (player.Gold >= __state)
			{
				return;
			}

			RzdiyHex030Rune? rune = player.GetRelic<RzdiyHex030Rune>();
			if (rune == null || player.Creature.IsDead)
			{
				return;
			}

			__result = GrantAfterAsync(__result, rune);
		}

		private static async Task GrantAfterAsync(Task original, RzdiyHex030Rune rune)
		{
			await original;
			await rune.GrantMaxHpForGoldLossAsync();
		}
	}
}
