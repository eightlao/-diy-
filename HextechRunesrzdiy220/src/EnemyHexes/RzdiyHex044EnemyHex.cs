using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Hooks;

namespace HextechRunesrzdiy220;

/// <summary>敌方「超前消费」：玩家每幕前 3/4/5 个属性锻造器价格翻倍。</summary>
/// <remarks>已买数量取自本幕的购买历史。历史随存档保存、联机各端一致，因此不需要另存计数，读档后也不会重新翻倍。</remarks>
public sealed class RzdiyHex044EnemyPower : EnemyHexPower
{
	internal const int ForgesDoubledAct1 = 3;
	internal const int ForgesDoubledAct2 = 4;
	internal const int ForgesDoubledAct3 = 5;

	[HarmonyPatch(typeof(Hook), nameof(Hook.ModifyMerchantPrice), typeof(IRunState), typeof(Player), typeof(MerchantEntry), typeof(decimal))]
	[PackPatch("enemy-hex.rzdiy-044.forge-price", "敌方海克斯：超前消费")]
	private static class ForgePricePatch
	{
		[HarmonyPostfix]
		private static void Postfix(IRunState runState, Player player, MerchantEntry entry, ref decimal __result)
		{
			if (__result > 0m
				&& entry is MerchantRelicEntry { Model: RandomForgeShopRelic }
				&& EnemyHexState.IsActive<RzdiyHex043Rune>(runState)
				&& CountForgesBoughtThisAct(runState, player) < EnemyHexRules.TierValue(runState, ForgesDoubledAct1, ForgesDoubledAct2, ForgesDoubledAct3))
			{
				__result *= 2m;
			}
		}
	}

	private static int CountForgesBoughtThisAct(IRunState runState, Player player)
	{
		int act = runState.CurrentActIndex;
		if (act < 0 || act >= runState.MapPointHistory.Count)
		{
			return 0;
		}

		return runState.MapPointHistory[act]
			.SelectMany(entry => entry.GetEntry(player.NetId).BoughtRelics)
			.Count(static id => ModelDb.GetByIdOrNull<RelicModel>(id) is HextechForgeBase);
	}
}
