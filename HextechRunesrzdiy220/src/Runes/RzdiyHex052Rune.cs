using MegaCrit.Sts2.Core.Models.Enchantments;

namespace HextechRunesrzdiy220;

/// <summary>「农夫乐事」（通用）：牌组和之后的卡牌奖励里，没有附魔的牌附上播种。</summary>
public sealed class RzdiyHex052Rune : PackHexRune
{
	private const decimal SownAmount = 1m;

	public override bool HasUponPickupEffect => true;

	public override Task AfterObtained()
	{
		foreach (CardModel card in Owner.Deck.Cards.Where(CanSow).ToList())
		{
			CardCmd.Enchant<Sown>(card, SownAmount);
		}

		Flash();
		return Task.CompletedTask;
	}

	public override bool TryModifyCardRewardOptionsLate(Player player, List<CardCreationResult> cardRewards, CardCreationOptions options)
	{
		if (player != Owner)
		{
			return false;
		}

		bool changed = false;
		foreach (CardCreationResult reward in cardRewards.Where(static reward => CanSow(reward.Card)))
		{
			CardModel sown = Owner.RunState.CloneCard(reward.Card);
			CardCmd.Enchant<Sown>(sown, SownAmount);
			reward.ModifyCard(sown, this);
			changed = true;
		}

		return changed;
	}

	private static bool CanSow(CardModel card)
	{
		return card.Enchantment == null && ModelDb.Enchantment<Sown>().CanEnchant(card);
	}
}
