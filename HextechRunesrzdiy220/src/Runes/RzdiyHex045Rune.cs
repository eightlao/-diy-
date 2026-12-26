using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Models.Enchantments;

namespace HextechRunesrzdiy220;

/// <summary>「蛇咬是对的」（通用）：拾起时选择任意张牌附魔稳定（保留）；战斗中所有带有保留的牌耗能为 2。</summary>
public sealed class RzdiyHex045Rune : PackHexRune
{
	private const int SteadyAmount = 1;
	private const decimal RetainCardCost = 2m;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		EnchantmentModel steady = ModelDb.Enchantment<Steady>();
		int eligibleCount = Owner.Deck.Cards.Count(steady.CanEnchant);
		if (eligibleCount == 0)
		{
			return;
		}

		IEnumerable<CardModel> selected = await CardSelectCmd.FromDeckForEnchantment(
			Owner,
			steady,
			SteadyAmount,
			new CardSelectorPrefs(CardSelectorPrefs.EnchantSelectionPrompt, 0, eligibleCount)
			{
				Cancelable = true,
				RequireManualConfirmation = true
			});
		foreach (CardModel card in selected)
		{
			Flash();
			CardCmd.Enchant<Steady>(card, SteadyAmount);
			CardCmd.Preview(card);
		}
	}

	public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
	{
		modifiedCost = originalCost;
		if (card.Owner != Owner
			|| card.EnergyCost.CostsX
			|| !(card.Keywords.Contains(CardKeyword.Retain) || card.Enchantment is Steady))
		{
			return false;
		}

		modifiedCost = RetainCardCost;
		return modifiedCost != originalCost;
	}
}
