using MegaCrit.Sts2.Core.Entities.Merchant;

namespace HextechRunesrzdiy180;

/// <summary>商店删牌价格不再增长，每当你删牌时获得50金币与3最大生命</summary>
public sealed partial class RzdiyHex058Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task BeforeCardRemoved(CardModel card)
	{
		if (card.Owner != Owner)
		{
			return;
		}

		Flash();
		await PlayerCmd.GainGold(50, Owner);
		await CreatureCmd.GainMaxHp(Owner.Creature, 3m);
	}

	// 原版 MerchantCardRemovalEntry.CalcCost = 基础价 + PriceIncrease * 已删次数。
	// 持有本符文时在 CalcCost 之后扣掉增长量，令 _cost 恒为首次删牌价（基础价）；
	// 其余商店折扣/加价照常基于这个基础价结算，与折扣/加价的钩子顺序无关。
	[PackPatch("rzdiy-hex058.removal-price", "回收利用", Hexes = [typeof(RzdiyHex058Rune)])]
	[HarmonyPatch(typeof(MerchantCardRemovalEntry), nameof(MerchantCardRemovalEntry.CalcCost))]
	private static class RzdiyHex058NoPriceGrowthPatch
	{
		[HarmonyPostfix]
		private static void Postfix(MerchantCardRemovalEntry __instance)
		{
			Player player = __instance.Player;
			if (player.GetRelic<RzdiyHex058Rune>() == null)
			{
				return;
			}

			int used = player.ExtraFields.CardShopRemovalsUsed;
			if (used <= 0)
			{
				return;
			}

			FieldInfo? costField = typeof(MerchantEntry).GetField("_cost", BindingFlags.Instance | BindingFlags.NonPublic);
			if (costField?.GetValue(__instance) is int current)
			{
				costField.SetValue(__instance, Math.Max(0, current - MerchantCardRemovalEntry.PriceIncrease * used));
			}
		}
	}
}
