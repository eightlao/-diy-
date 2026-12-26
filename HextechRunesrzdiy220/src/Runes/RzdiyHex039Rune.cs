using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunesrzdiy220;

/// <summary>「古怪的旧机箱」（通用）：拾起时，将所有能力牌变化为白噪声+；集齐三件「古怪的」时合成<see cref="RzdiyHex040Rune">幸运方块</see>。</summary>
public sealed class RzdiyHex039Rune : PackHexRune
{
	protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<WhiteNoise>(upgrade: true)];

	// 「通用（第一幕不出现，括号内容不显示）」：第一幕不出现在候选池里。
	protected override bool IsSelectable(Player player) => player.RunState.CurrentActIndex > 0;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		// 合成会移除自身，先留下持有者。
		Player owner = Owner;
		List<CardTransformation> transformations = owner.Deck.Cards
			.Where(static card => card.IsTransformable && card.Type == CardType.Power)
			.Select(card => new CardTransformation(card, UpgradedCards.CreateForDeck<WhiteNoise>(owner)))
			.ToList();
		if (transformations.Count > 0)
		{
			Flash();
			await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout);
		}

		await RzdiyHex040Rune.TryAssembleAsync(owner);
	}
}
