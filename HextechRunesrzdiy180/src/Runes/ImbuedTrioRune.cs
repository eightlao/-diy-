using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Models.Enchantments;

namespace HextechRunesrzdiy180;

/// <summary>
/// 注能!注能!注能!（通用，棱彩）：拾起时，从牌组中选择 3 张可附魔的牌，为其附魔注能。
/// </summary>
public sealed class ImbuedTrioRune : HextechRelicBase
{
	private const int CardCount = 3;
	private const int EnchantmentAmount = 1;

	public override bool HasUponPickupEffect => true;

	public override bool IsAvailableForPlayer(Player player)
	{
		return true;
	}

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new CardsVar(CardCount)
	];


	public override async Task AfterObtained()
	{
		EnchantmentModel canonicalEnchantment = ModelDb.Enchantment<Imbued>();
		IEnumerable<CardModel> selectedCards = await CardSelectCmd.FromDeckForEnchantment(
			Owner,
			canonicalEnchantment,
			EnchantmentAmount,
			new CardSelectorPrefs(CardSelectorPrefs.EnchantSelectionPrompt, CardCount));
		foreach (CardModel selected in selectedCards)
		{
			Flash();
			CardCmd.Enchant(canonicalEnchantment.ToMutable(), selected, EnchantmentAmount);
			CardCmd.Preview(selected);
		}
	}

	// 原版 Imbued 只能附魔技能牌；本海克斯把牌类型限制放开到攻击/能力牌（效果保持不变），
	// 其余限制（状态/诅咒/任务、牌组里的不可打出牌、已带其他附魔）仍按原版 CanEnchant 的口径判定。
	[HarmonyPatch(typeof(EnchantmentModel), nameof(EnchantmentModel.CanEnchant))]
	[PackPatch("rune.imbued-trio.any-card-type", "注能!注能!注能!", Hexes = [typeof(ImbuedTrioRune)])]
	private static class ImbuedCanEnchantAnyCardPatch
	{
		[HarmonyPostfix]
		private static void Postfix(EnchantmentModel __instance, CardModel card, ref bool __result)
		{
			if (__instance is not Imbued imbued) return;
			if (__result
				|| card.Type is not (CardType.Attack or CardType.Power)
				|| card.Owner == null
				|| card.Owner.GetRelic<ImbuedTrioRune>() == null)
			{
				return;
			}

			if (card.Pile is { Type: PileType.Deck } && card.Keywords.Contains(CardKeyword.Unplayable))
			{
				return;
			}

			if (card.Enchantment != null && (!imbued.IsStackable || card.Enchantment is not Imbued))
			{
				return;
			}

			__result = true;
		}
	}
}
