namespace HextechRunesrzdiy180;

/// <summary>为牌组中没有附魔的牌添加附魔：播种。为之后所有的卡牌奖励附魔：播种。</summary>
public sealed partial class RzdiyHex052Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	public override Task AfterObtained()
	{
		RzdiyHexSownHelper.EnchantDeck(Owner);
		Flash();
		return Task.CompletedTask;
	}

	public override bool TryModifyCardRewardOptionsLate(Player player, List<CardCreationResult> cardRewards, CardCreationOptions options)
	{
		return player == Owner && RzdiyHexSownHelper.TryEnchantRewardOptions(Owner, cardRewards, this);
	}
}
