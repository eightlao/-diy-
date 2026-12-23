namespace HextechRunesrzdiy180;

/// <summary>死亡收割（铁甲战士，白银）：拾起时获得一张自定义的「死亡收割」牌。</summary>
public sealed class DeathReaperRune : HextechRelicBase
{
	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<DeathReaperCard>()
	];

	public override bool IsAvailableForPlayer(Player player) => IsIroncladPlayer(player);

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<DeathReaperCard>(DynamicVars.Cards.IntValue);
	}
}
