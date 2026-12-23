namespace HextechRunesrzdiy180;

/// <summary>拾起时，获得一瓶药水，获得50金币，将你的最大生命提升五，获得一张牌，随机升级一张牌</summary>
public sealed partial class RzdiyHex112Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	// 2026-12-22 round119 新 E：获得一瓶药水、50金币、最大生命+5、获得一张牌、随机升级一张牌。
	// 「获得药水和卡牌参考原版遗物失物盒」→ 同 LostCoffer 的 RewardsCmd.OfferCustom：
	//   CardReward(角色卡池/Other/RegularEncounter, 3 选 1) + PotionReward。
	// 药水仍按 round44 的稳定加权选出（10/25/65，同分布），再用 PotionReward 展示，保多人一致。
	public override async Task AfterObtained()
	{
		await PlayerCmd.GainGold(50, Owner);
		await CreatureCmd.GainMaxHp(Owner.Creature, 5m);

		List<Reward> rewards = [];
		CardCreationOptions cardOptions = new(
			[Owner.Character.CardPool],
			CardCreationSource.Other,
			CardRarityOddsType.RegularEncounter);
		rewards.Add(new CardReward(cardOptions, 3, Owner));
		PotionModel? potion = PickStableOutOfCombatPotion(Owner);
		if (potion != null)
		{
			rewards.Add(new PotionReward(potion.ToMutable(), Owner));
		}

		await RewardsCmd.OfferCustom(Owner, rewards);

		// 领完牌后（新选的牌也已入牌组）再随机升级一张可升级牌。
		List<CardModel> upgradable = Owner.Deck.Cards.Where(static card => card.IsUpgradable).ToList();
		if (upgradable.Count > 0)
		{
			CardModel chosen = HextechStableRandom.Pick(
				upgradable,
				(RunState)Owner.RunState,
				HextechStableRandom.CardKey,
				"rdiy-112-upgrade",
				HextechStableRandom.PlayerKey(Owner));
			CardCmd.Upgrade(chosen);
		}

		Flash();
	}

	// 多人同步：原版 CreateRandomPotionsOutOfCombat(Owner.PlayerRng.NonCombatGeneration) 会读取玩家本地 RNG。
	// 改为 HextechStableRandom 的同分布随机（10% rare / 25% uncommon / 65% common），同状态同结果。
	private static PotionModel? PickStableOutOfCombatPotion(Player owner)
	{
		RunState runState = (RunState)owner.RunState;
		List<PotionModel> pool = PotionFactory.GetPotionOptions(owner).ToList();
		if (pool.Count == 0)
		{
			return null;
		}

		int rarityRoll = HextechStableRandom.Index(runState, 100, "rdiy-112-potion-rarity", HextechStableRandom.PlayerKey(owner));
		PotionRarity rarity = rarityRoll < 10 ? PotionRarity.Rare : rarityRoll < 35 ? PotionRarity.Uncommon : PotionRarity.Common;
		List<PotionModel> candidates = pool.Where(p => p.Rarity == rarity).ToList();
		if (candidates.Count == 0)
		{
			candidates = pool;
		}

		return HextechStableRandom.Pick(candidates, runState, HextechStableRandom.PotionKey, "rdiy-112-potion", HextechStableRandom.PlayerKey(owner));
	}

}
