namespace HextechRunesrzdiy180;

/// <summary>获得一张耗尽（耗尽能耗减一，同其它蓝色塔一移植，括号内容不显示）</summary>
public sealed partial class RzdiyHex001Rune : RzdiyHexBatchRune
{
	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<RzdiyConsumeCard>()
	];

	protected override bool IsRoleAllowed(Player player) => IsDefectPlayer(player);

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<RzdiyConsumeCard>(1);
	}
}
