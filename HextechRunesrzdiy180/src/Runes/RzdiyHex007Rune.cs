namespace HextechRunesrzdiy180;

/// <summary>将三张伤口加入你的牌组，能量上限+1</summary>
public sealed partial class RzdiyHex007Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Wound>()
	];
	protected override bool IsRoleAllowed(Player player) => IsIroncladPlayer(player);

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
