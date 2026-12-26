namespace HextechRunesrzdiy220;

/// <summary>敌方「金币灿灿」：玩家获得的金币减少 25%/40%/60%。战斗外也生效，因此挂在获得金币的命令上。</summary>
public sealed class GoldRichesEnemyPower : EnemyHexPower
{
	[HarmonyPatch(typeof(PlayerCmd), nameof(PlayerCmd.GainGold), typeof(decimal), typeof(Player), typeof(bool))]
	[PackPatch("enemy-hex.gold-riches.reduced-gold", "敌方海克斯：金币灿灿")]
	private static class ReducedGoldPatch
	{
		[HarmonyPrefix]
		private static void Prefix(Player player, ref decimal amount)
		{
			if (amount > 0m && EnemyHexState.IsActive<GoldRichesRune>(player.RunState))
			{
				amount *= 1m - EnemyHexRules.TierValue(player.RunState, 25, 40, 60) / 100m;
			}
		}
	}
}
