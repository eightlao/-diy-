using MegaCrit.Sts2.Core.Saves;

namespace HextechRunesrzdiy180;

/// <summary>「机械降神」（通用）：拾起时将一张机械降神加入牌组。</summary>
public sealed class RzdiyHex028Rune : PackHexRune
{
	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<DeusExMachinaCard>(),
		HoverTipFactory.FromCard<MiracleCard>()
	];

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Flash();
		CardModel card = Owner.RunState.CreateCard<DeusExMachinaCard>(Owner);
		CardPileAddResult result = await CardPileCmd.Add(card, PileType.Deck);
		SaveManager.Instance.MarkCardAsSeen(card);
		CardCmd.PreviewCardPileAdd(result, 2f);
	}
}
