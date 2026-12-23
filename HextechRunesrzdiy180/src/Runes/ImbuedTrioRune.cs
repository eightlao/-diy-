using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Models.Enchantments;

namespace HextechRunesrzdiy180;

/// <summary>「注能！注能！注能！」（通用）：拾起时，从牌组中选择 3 张牌，为其附魔注能，攻击牌和能力牌也可以选择。</summary>
public sealed class ImbuedTrioRune : PackHexRune
{
	private const int CardCount = 3;
	private const int EnchantmentAmount = 1;

	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new CardsVar(CardCount)
	];

	public override async Task AfterObtained()
	{
		EnchantmentModel imbued = ModelDb.Enchantment<Imbued>();
		CardSelectorPrefs prefs = new(CardSelectorPrefs.EnchantSelectionPrompt, CardCount);
		foreach (CardModel card in await CardSelectCmd.FromDeckForEnchantment(Owner, imbued, EnchantmentAmount, prefs))
		{
			Flash();
			CardCmd.Enchant(imbued.ToMutable(), card, EnchantmentAmount);
			CardCmd.Preview(card);
		}
	}

	/// <summary>原版的注能只能用在技能牌上，这里放开到攻击牌和能力牌，其余限制与原版相同。</summary>
	[HarmonyPatch(typeof(EnchantmentModel), nameof(EnchantmentModel.CanEnchant))]
	[PackPatch("rune.imbued-trio.any-card-type", "注能！注能！注能！", Hexes = [typeof(ImbuedTrioRune)], CopiesVanillaLogic = true)]
	private static class AnyCardTypePatch
	{
		[HarmonyPostfix]
		private static void Postfix(EnchantmentModel __instance, CardModel card, ref bool __result)
		{
			if (__result
				|| __instance is not Imbued
				|| card.IsCanonical
				|| card.Type is not (CardType.Attack or CardType.Power)
				|| card.Owner?.GetRelic<ImbuedTrioRune>() == null)
			{
				return;
			}

			bool isUnplayableInDeck = card.Pile?.Type == PileType.Deck && card.Keywords.Contains(CardKeyword.Unplayable);
			bool canStack = card.Enchantment == null || (__instance.IsStackable && card.Enchantment is Imbued);
			__result = !isUnplayableInDeck && canStack;
		}
	}
}
