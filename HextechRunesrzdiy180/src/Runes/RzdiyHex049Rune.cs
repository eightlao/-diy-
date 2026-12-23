using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunesrzdiy180;

/// <summary>拾起时，将你的打击全部替换为球状闪电，防御全部替换为充电</summary>
public sealed partial class RzdiyHex049Rune : RzdiyHexBatchRune
{
	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<BallLightning>(),
		HoverTipFactory.FromCard<ChargeBattery>()
	];

	protected override bool IsRoleAllowed(Player player) => IsDefectPlayer(player) && player.RunState.CurrentActIndex == 0;

	public override async Task AfterObtained()
	{
		// round136：跨角色获取时「每个角色的牌标签不同」——不能只认 CardTag.Strike/Defend，
		// 再兜底认原版基础打击/防御的 ModelId（STRIKE_IRONCLAD / DEFEND_FOOL 等）并保留已升级等级。
		List<CardModel> cards = Owner.Deck.Cards
			.Where(static card => card.IsTransformable && (IsStrikeTarget(card) || IsDefendTarget(card)))
			.ToList();
		if (cards.Count == 0)
		{
			return;
		}

		List<CardTransformation> transformations = cards
			.Select(card =>
			{
				CardModel replacement = IsStrikeTarget(card)
					? Owner.RunState.CreateCard<BallLightning>(Owner)
					: Owner.RunState.CreateCard<ChargeBattery>(Owner);
				return CardTransformUpgradeHelper.CreateFixedReplacementTransformation(card, replacement);
			})
			.ToList();
		Flash();
		PackLog.Info("Rzdiy049", $"transform targets={cards.Count} (strike={cards.Count(IsStrikeTarget)}, defend={cards.Count(IsDefendTarget)}), owner={Owner.Character.Id.Entry}");
		await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout);
	}

	private static bool IsStrikeTarget(CardModel card)
	{
		return card.Tags.Contains(CardTag.Strike)
			|| card.Id.Entry.StartsWith("STRIKE_", StringComparison.Ordinal);
	}

	private static bool IsDefendTarget(CardModel card)
	{
		return card.Tags.Contains(CardTag.Defend)
			|| card.Id.Entry.StartsWith("DEFEND_", StringComparison.Ordinal);
	}
}
