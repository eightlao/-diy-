using MegaCrit.Sts2.Core.Hooks;

namespace HextechRunesrzdiy180;

/// <summary>敌方「稀世珍宝」：每幕前 2/3/3 个宝箱是空的。效果在宝箱生成时判定，能力本身没有行为。</summary>
public sealed class RareTreasureEnemyPower : EnemyHexPower
{
	[HarmonyPatch(typeof(Hook), nameof(Hook.ShouldGenerateTreasure))]
	[PackPatch("enemy-hex.rare-treasure.empty-chest", "敌方海克斯：稀世珍宝")]
	private static class EmptyChestPatch
	{
		[HarmonyPostfix]
		private static void Postfix(IRunState runState, ref bool __result)
		{
			if (!__result || !EnemyHexState.IsActive<RareTreasureRune>(runState))
			{
				return;
			}

			int act = runState.CurrentActIndex;
			if (act < 0 || act >= runState.MapPointHistory.Count)
			{
				return;
			}

			// 当前房间已写入本幕历史，所以第一个宝箱房时计数为 1。
			int treasureRooms = runState.MapPointHistory[act].Count(static entry => entry.HasRoomOfType(RoomType.Treasure));
			if (treasureRooms > 0 && treasureRooms <= EnemyHexRules.TierValue(runState, 2, 3, 3))
			{
				__result = false;
			}
		}
	}
}
