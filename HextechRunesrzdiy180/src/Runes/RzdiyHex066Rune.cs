using MegaCrit.Sts2.Core.Models.CardPools;

namespace HextechRunesrzdiy180;

/// <summary>立即获得三组无色牌选牌</summary>
public sealed partial class RzdiyHex066Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Flash();
		List<Reward> rewards = [];
		for (int i = 0; i < 3; i++)
		{
			CardCreationOptions options = CardCreationOptions.ForNonCombatWithDefaultOdds(
				[ModelDb.CardPool<ColorlessCardPool>()]);
			rewards.Add(new CardReward(options, 3, Owner));
		}

		await RewardsCmd.OfferCustom(Owner, rewards);
	}
}
