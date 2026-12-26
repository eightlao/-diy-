namespace HextechRunesrzdiy220;

/// <summary>「不愈之伤」（战士）：拾起时将 3 张伤口加入牌组；能量上限加 1。</summary>
public sealed class RzdiyHex007Rune : PackHexRune
{
	protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<Wound>()];

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<Wound>(3);
	}

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return player == Owner ? amount + 1m : amount;
	}
}
