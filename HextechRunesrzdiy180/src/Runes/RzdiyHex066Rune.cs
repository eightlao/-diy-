using MegaCrit.Sts2.Core.Models.CardPools;

namespace HextechRunesrzdiy180;

/// <summary>「超立方体」（通用）：拾起时获得 3 组无色牌奖励，每组三选一。</summary>
public sealed class RzdiyHex066Rune : PackHexRune
{
	private const int RewardCount = 3;
	private const int CardsPerReward = 3;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Flash();
		List<Reward> rewards = [];
		for (int i = 0; i < RewardCount; i++)
		{
			CardCreationOptions options = CardCreationOptions.ForNonCombatWithDefaultOdds([ModelDb.CardPool<ColorlessCardPool>()]);
			rewards.Add(new CardReward(options, CardsPerReward, Owner));
		}

		await RewardsCmd.OfferCustom(Owner, rewards);
	}
}
