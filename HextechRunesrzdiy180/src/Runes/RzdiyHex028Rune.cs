using MegaCrit.Sts2.Core.Saves;

namespace HextechRunesrzdiy180;

/// <summary>获得一张机械降神</summary>
public sealed partial class RzdiyHex028Rune : RzdiyHexBatchRune
{
	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<DeusExMachinaCard>(),
		HoverTipFactory.FromCard<MiracleCard>()
	];

	protected override bool IsRoleAllowed(Player player) => true;

	// 机械降神（Deus Ex Machina，StS1 观者稀有技能）与本文件配套的 Extra_group2.cs 中实装：
	// 无法打出；抽到时将 2（升级 3）张“奇迹”加入手牌，并消耗自身。
	public override async Task AfterObtained()
	{
		Flash();
		CardModel card = Owner.RunState.CreateCard<DeusExMachinaCard>(Owner);
		CardPileAddResult result = await CardPileCmd.Add(card, PileType.Deck);
		SaveManager.Instance.MarkCardAsSeen(card);
		CardCmd.PreviewCardPileAdd(result, 2f);
	}
}
