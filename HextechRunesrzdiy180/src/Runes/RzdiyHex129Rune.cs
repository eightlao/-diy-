namespace HextechRunesrzdiy180;

/// <summary>将一张散热片加入牌组（能耗减一，括号内容不显示）</summary>
public sealed partial class RzdiyHex129Rune : RzdiyHexBatchRune
{
	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<RzdiyHex129Card>()
	];

	public override bool HasUponPickupEffect => true;

	protected override bool IsRoleAllowed(Player player) => IsDefectPlayer(player);

	public override async Task AfterObtained()
	{
		Flash();
		// 一比一复刻塔一 Heatsink，按原描述把 1 费降为 0 费后加入牌组（卡牌本体见 Extra_group6.cs）。
		await AddCardCopiesToDeckOrHand<RzdiyHex129Card>(1);
	}
}
