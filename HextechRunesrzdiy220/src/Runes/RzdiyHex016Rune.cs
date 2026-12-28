using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunesrzdiy220;

/// <summary>「紧急降落」（储君，仅第三幕出现）：拾起时，将所有打击变化为迫降，保留升级等级。</summary>
public sealed class RzdiyHex016Rune : PackHexRune
{
	protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<CrashLanding>()];

	public override bool HasUponPickupEffect => true;

	// 「储君（仅第三幕出现，括号内容不显示）」：只在第三幕（索引 2）进入候选池；牌组里没有可变的打击 → 不出现。
	protected override bool IsSelectable(Player player) => IsOfferedInAct(player.RunState.CurrentActIndex) && player.Deck.Cards.Any(IsTransformableStrike);

	/// <summary>仅第三幕（索引 2）进入候选；其它幕（含额外/未知幕索引）不出现。</summary>
	internal static bool IsOfferedInAct(int currentActIndex) => currentActIndex == 2;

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
