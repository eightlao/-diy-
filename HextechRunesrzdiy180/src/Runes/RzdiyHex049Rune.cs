using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunesrzdiy180;

/// <summary>「机械动力」（故障机器人，第一幕出现）：拾起时，将所有打击变化为球状闪电、所有防御变化为充电，保留升级等级。</summary>
public sealed class RzdiyHex049Rune : PackHexRune
{
	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<BallLightning>(),
		HoverTipFactory.FromCard<ChargeBattery>()
	];

	public override bool HasUponPickupEffect => true;

	protected override bool IsSelectable(Player player) => player.RunState.CurrentActIndex == 0;

	public override async Task AfterObtained()
	{
		List<CardTransformation> transformations = Owner.Deck.Cards
			.Where(static card => card.IsTransformable && (IsStrike(card) || IsDefend(card)))
			.Select(card => CardTransformUpgradeHelper.CreateFixedReplacementTransformation(card, CreateReplacement(card)))
			.ToList();
		if (transformations.Count == 0)
		{
			return;
		}

		Flash();
		await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout);
	}

	private CardModel CreateReplacement(CardModel card)
	{
		return IsStrike(card)
			? Owner.RunState.CreateCard<BallLightning>(Owner)
			: Owner.RunState.CreateCard<ChargeBattery>(Owner);
	}

	// 其他模组的角色不一定给初始牌加标签，再按 ID 前缀认一次。
	private static bool IsStrike(CardModel card)
	{
		return card.Tags.Contains(CardTag.Strike) || card.Id.Entry.StartsWith("STRIKE_", StringComparison.Ordinal);
	}

	private static bool IsDefend(CardModel card)
	{
		return card.Tags.Contains(CardTag.Defend) || card.Id.Entry.StartsWith("DEFEND_", StringComparison.Ordinal);
	}
}
