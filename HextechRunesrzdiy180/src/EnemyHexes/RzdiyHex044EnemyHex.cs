using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Hooks;
using System.Runtime.CompilerServices;

namespace HextechRunesrzdiy180;

// ============================================================================
// 044 超前消费（敌方，棱彩）
// 原文：你的前2/3/4个属性锻造器费用翻倍。
// 属性锻造器只在商店有「费用」：随机属性锻造器商店条目（RandomForgeShopRelic）。
// 当前幕里该玩家已购买（AfterItemPurchased）的随机属性锻造器不足 2/3/4 个时，
// Hook.ModifyMerchantPrice 的最终价格（折后）翻倍；达到次数后恢复正常价。
// ============================================================================

internal static class RzdiyHex044State
{
	private sealed class Counter
	{
		internal int Act = -1;
		internal int Count;
	}

	private static readonly ConditionalWeakTable<IRunState, Dictionary<ulong, Counter>> Counters = new();

	internal static int GetCount(IRunState runState, ulong netId)
	{
		if (!Counters.TryGetValue(runState, out Dictionary<ulong, Counter>? byNetId)
			|| !byNetId.TryGetValue(netId, out Counter? counter))
		{
			return 0;
		}

		if (counter.Act != runState.CurrentActIndex)
		{
			counter.Act = runState.CurrentActIndex;
			counter.Count = 0;
		}

		return counter.Count;
	}

	internal static void Record(IRunState runState, ulong netId)
	{
		Dictionary<ulong, Counter> byNetId = Counters.GetOrCreateValue(runState);
		if (!byNetId.TryGetValue(netId, out Counter? counter))
		{
			counter = new Counter();
			byNetId[netId] = counter;
		}

		if (counter.Act != runState.CurrentActIndex)
		{
			counter.Act = runState.CurrentActIndex;
			counter.Count = 0;
		}

		counter.Count++;
	}
}

[HarmonyPatch(typeof(Hook), nameof(Hook.ModifyMerchantPrice), typeof(IRunState), typeof(Player), typeof(MerchantEntry), typeof(decimal))]
internal static class RzdiyHex044PriceHook
{
	[HarmonyPostfix]
	private static void Postfix(IRunState runState, Player player, MerchantEntry entry, ref decimal __result)
	{
		if (__result <= 0m
			|| entry is not MerchantRelicEntry relicEntry
			|| relicEntry.Model is not RandomForgeShopRelic
			|| !PackEnemyHexState.IsActive(runState, typeof(RzdiyHex043Rune)))
		{
			return;
		}

		int limit = RzdiyEnemyHexShared.TierValue(runState, 2, 3, 4);
		if (RzdiyHex044State.GetCount(runState, player.NetId) >= limit)
		{
			return;
		}

		__result *= 2m;
	}
}

[HarmonyPatch(typeof(Hook), nameof(Hook.AfterItemPurchased), typeof(IRunState), typeof(Player), typeof(MerchantEntry), typeof(int))]
internal static class RzdiyHex044PurchaseHook
{
	[HarmonyPostfix]
	private static void Postfix(IRunState runState, Player player, MerchantEntry itemPurchased, int goldSpent)
	{
		if (itemPurchased is MerchantRelicEntry relicEntry && relicEntry.Model is RandomForgeShopRelic)
		{
			RzdiyHex044State.Record(runState, player.NetId);
		}
	}
}

/// <summary>044 的占位 Power（实际效果在 044 的 Harmony 钩子里）。</summary>
public sealed class RzdiyHex044EnemyPower : PowerModel
{
	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override bool IsVisibleInternal => false;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => Array.Empty<IHoverTip>(); // 文本严格对齐 H：不显示额外悬浮提示
}
