namespace HextechRunesrzdiy220;

/// <summary>「小屋子」（通用）：拾起时获得 50 金币和 5 点最大生命，再获得一次卡牌奖励和一瓶药水，最后随机升级一张牌。</summary>
public sealed class RzdiyHex112Rune : PackHexRune
{
	private const int GoldGain = 50;
	private const decimal MaxHpGain = 5m;
	private const int CardChoices = 3;

	// 与原版战斗外随机药水的稀有度分布相同。
	private const int RareChancePercent = 10;
	private const int UncommonChancePercent = 25;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		await PlayerCmd.GainGold(GoldGain, Owner);
		await CreatureCmd.GainMaxHp(Owner.Creature, MaxHpGain);
		await OfferRewards();

		// 刚领取的牌也可能被升级。
		List<CardModel> upgradable = Owner.Deck.Cards.Where(static card => card.IsUpgradable).ToList();
		if (upgradable.Count > 0)
		{
			CardCmd.Upgrade(HextechStableRandom.Pick(
				upgradable,
				(RunState)Owner.RunState,
				HextechStableRandom.CardKey,
				"rdiy-112-upgrade",
				HextechStableRandom.PlayerKey(Owner)));
		}

		Flash();
	}

	private async Task OfferRewards()
	{
		CardCreationOptions cardOptions = new([Owner.Character.CardPool], CardCreationSource.Other, CardRarityOddsType.RegularEncounter);
		List<Reward> rewards = [new CardReward(cardOptions, CardChoices, Owner)];
		if (PickPotion() is { } potion)
		{
			rewards.Add(new PotionReward(potion.ToMutable(), Owner));
		}

		await RewardsCmd.OfferCustom(Owner, rewards);
	}

	// 不用原版的随机药水：它消耗玩家的随机数序列，会改变之后的随机结果。
	private PotionModel? PickPotion()
	{
		RunState runState = (RunState)Owner.RunState;
		string playerKey = HextechStableRandom.PlayerKey(Owner);
		List<PotionModel> pool = PotionFactory.GetPotionOptions(Owner).ToList();
		if (pool.Count == 0)
		{
			return null;
		}

		int roll = HextechStableRandom.Index(runState, 100, "rdiy-112-potion-rarity", playerKey);
		PotionRarity rarity = roll switch
		{
			< RareChancePercent => PotionRarity.Rare,
			< RareChancePercent + UncommonChancePercent => PotionRarity.Uncommon,
			_ => PotionRarity.Common
		};
		List<PotionModel> candidates = pool.Where(potion => potion.Rarity == rarity).ToList();
		return HextechStableRandom.Pick(candidates.Count > 0 ? candidates : pool, runState, HextechStableRandom.PotionKey, "rdiy-112-potion", playerKey);
	}
}
