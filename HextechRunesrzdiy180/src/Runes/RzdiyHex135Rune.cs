namespace HextechRunesrzdiy180;

/// <summary>获得一张斋戒（能耗减一，括号内容不显示）</summary>
public sealed partial class RzdiyHex135Rune : RzdiyHexBatchRune
{
	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<RzdiyHex135Card>()
	];

	public override bool HasUponPickupEffect => true;

	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task AfterObtained()
	{
		Flash();
		// 一比一复刻塔一 Fasting（卡牌本体见 Extra_group6.cs）。
		await AddCardCopiesToDeckOrHand<RzdiyHex135Card>(1);
	}
}
