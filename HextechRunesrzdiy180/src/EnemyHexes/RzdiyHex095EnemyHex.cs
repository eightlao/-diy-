using MegaCrit.Sts2.Core.Hooks;

namespace HextechRunesrzdiy180;

/// <summary>敌方「安东尼的怨恨」：玩家每移除牌组中的一张牌，失去 4/8/12 点生命。</summary>
public sealed class RzdiyHex095EnemyPower : EnemyHexPower
{
	[HarmonyPatch(typeof(Hook), nameof(Hook.BeforeCardRemoved), typeof(IRunState), typeof(CardModel))]
	[PackPatch("enemy-hex.rzdiy-095.removal-hp-loss", "敌方海克斯：安东尼的怨恨")]
	private static class RemovalHpLossPatch
	{
		[HarmonyPostfix]
		private static void Postfix(IRunState runState, CardModel card, ref Task __result)
		{
			if (card.Owner is { Creature.IsDead: false } owner && EnemyHexState.IsActive<RzdiyHex096Rune>(runState))
			{
				__result = LoseHpAfterAsync(__result, runState, owner.Creature);
			}
		}

		private static async Task LoseHpAfterAsync(Task original, IRunState runState, Creature creature)
		{
			await original;
			if (!creature.IsDead)
			{
				await CreatureCmd.SetCurrentHp(creature, Math.Max(0, creature.CurrentHp - EnemyHexRules.TierValue(runState, 4, 8, 12)));
			}
		}
	}
}
