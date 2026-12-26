using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunesrzdiy220;

/// <summary>「紧急降落」（储君）：拾起时，将所有打击变化为迫降，保留升级等级。</summary>
public sealed class RzdiyHex016Rune : PackHexRune
{
	protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<CrashLanding>()];

	public override bool HasUponPickupEffect => true;

	// 牌组里没有可变的打击 → 不出现。
	protected override bool IsSelectable(Player player) => player.Deck.Cards.Any(IsTransformableStrike);

	private static bool IsTransformableStrike(CardModel card)
	{
		return card.IsTransformable && card.IsBasicStrikeOrDefend && card.Type == CardType.Attack;
	}

	public override async Task AfterObtained()
	{
		List<CardTransformation> transformations = Owner.Deck.Cards
			.Where(IsTransformableStrike)
			.Select(card => CardTransformUpgradeHelper.CreateFixedReplacementTransformation(card, Owner.RunState.CreateCard<CrashLanding>(Owner)))
			.ToList();
		if (transformations.Count == 0)
		{
			return;
		}

		Flash();
		await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout);
	}
}
