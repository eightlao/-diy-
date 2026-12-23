namespace HextechRunesrzdiy180;

/// <summary>获得一张发掘</summary>
public sealed partial class RzdiyHex085Rune : RzdiyHexBatchRune
{
	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<RzdiyHex085Card>()
	];

	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	// 原版没有名为「发掘」的牌：用本组新建的 RzdiyHex085Card（塔一铁甲战士稀有技能 Exhume 一比一复刻，卡图 sts1_exhume_art.png）
	// 放入牌组。该卡由 lead 注册进 TokenCardPool 并补 RZDIY_HEX085_CARD.* 本地化。
	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<RzdiyHex085Card>(1);
	}
}
