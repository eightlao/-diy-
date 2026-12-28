using MegaCrit.Sts2.Core.Models.Enchantments;

namespace HextechRunesrzdiy220;

/// <summary>「农夫乐事」（通用）：拾起时随机为牌组中一半未附魔的牌附魔播种；此后每次卡牌奖励随机为其中至多两张未附魔的牌附魔播种。</summary>
public sealed class RzdiyHex052Rune : PackHexRune
{
	private const decimal SownAmount = 1m;
	private const int MaxRewardCards = 2;

	public override bool HasUponPickupEffect => true;

	/// <summary>拾起时附魔数量：可附魔牌数的一半，向下取整（与 104 的「随机一半」同口径）。</summary>
	internal static int PickupEnchantCount(int eligibleCount)
	{
		return Math.Max(0, eligibleCount) / 2;
	}

	/// <summary>每次卡牌奖励随机附魔数量：至多两张；可附魔牌不足两张时全部附魔。</summary>
	internal static int RewardEnchantCount(int eligibleCount)
	{
		return Math.Min(MaxRewardCards, Math.Max(0, eligibleCount));
	}

	public override Task AfterObtained()
	{
		List<CardModel> eligible = Owner.Deck.Cards.Where(CanSow).ToList();
		List<CardModel> picked = HextechStableRandom.PickDistinct(
			eligible,
			PickupEnchantCount(eligible.Count),
			(RunState)Owner.RunState,
			HextechStableRandom.CardKey,
			"rdiy-052-sown",
			HextechStableRandom.PlayerKey(Owner));
		if (picked.Count > 0)
		{
			foreach (CardModel card in picked)
			{
				CardCmd.Enchant<Sown>(card, SownAmount);
			}

			Flash();
		}

		return Task.CompletedTask;
	}

	public override bool TryModifyCardRewardOptionsLate(Player player, List<CardCreationResult> cardRewards, CardCreationOptions options)
	{
		if (player != Owner)
		{
			return false;
		}

		List<CardCreationResult> eligible = cardRewards.Where(static reward => CanSow(reward.Card)).ToList();
		int count = RewardEnchantCount(eligible.Count);
		if (count == 0)
		{
			return false;
		}

		List<CardCreationResult> picked = HextechStableRandom.PickDistinct(
			eligible,
			count,
			(RunState)Owner.RunState,
			static reward => HextechStableRandom.CardKey(reward.Card),
			"rdiy-052-reward",
			HextechStableRandom.PlayerKey(Owner));
		foreach (CardCreationResult reward in picked)
		{
			CardModel sown = Owner.RunState.CloneCard(reward.Card);
			CardCmd.Enchant<Sown>(sown, SownAmount);
			reward.ModifyCard(sown, this);
		}

		return true;
	}

	private static bool CanSow(CardModel card)
	{
		return card.Enchantment == null && ModelDb.Enchantment<Sown>().CanEnchant(card);
	}
}
