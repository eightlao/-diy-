using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Models.Enchantments;

namespace HextechRunesrzdiy180;

/// <summary>选择任意张牌，为其附魔保留，你所有带有保留的牌会调整为两费</summary>
public sealed partial class RzdiyHex045Rune : RzdiyHexBatchRune
{
	public override bool HasUponPickupEffect => true;


	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task AfterObtained()
	{
		EnchantmentModel canonicalEnchantment = ModelDb.Enchantment<Steady>();
		List<CardModel> eligible = Owner.Deck.Cards.Where(canonicalEnchantment.CanEnchant).ToList();
		if (eligible.Count == 0)
		{
			return;
		}

		IEnumerable<CardModel> selected = await CardSelectCmd.FromDeckForEnchantment(
			Owner,
			canonicalEnchantment,
			1,
			new CardSelectorPrefs(CardSelectorPrefs.EnchantSelectionPrompt, 0, eligible.Count)
			{
				Cancelable = true,
				RequireManualConfirmation = true
			});
		foreach (CardModel card in selected)
		{
			Flash();
			CardCmd.Enchant(canonicalEnchantment.ToMutable(), card, 1m);
			CardCmd.Preview(card);
		}
	}

	// “所有带有保留的牌会调整为两费”：战斗中带保留词条（或稳定附魔）的己方牌费用固定为 2。
	public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
	{
		modifiedCost = originalCost;
		if (card.Owner != Owner
			|| card.EnergyCost.CostsX
			|| !(card.Keywords.Contains(CardKeyword.Retain) || card.Enchantment is Steady))
		{
			return false;
		}

		modifiedCost = 2m;
		return originalCost != modifiedCost;
	}
}
