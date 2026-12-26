using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunesrzdiy220;

/// <summary>「古怪的破背包」（通用）：拾起时，将所有技能牌变化为声东击西+；集齐三件「古怪的」时合成<see cref="RzdiyHex040Rune">幸运方块</see>。</summary>
public sealed class RzdiyHex038Rune : PackHexRune
{
	protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<Distraction>(upgrade: true)];

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		// 合成会移除自身，先留下持有者。
		Player owner = Owner;
		List<CardTransformation> transformations = owner.Deck.Cards
			.Where(static card => card.IsTransformable && card.Type == CardType.Skill)
			.Select(card => new CardTransformation(card, UpgradedCards.CreateForDeck<Distraction>(owner)))
			.ToList();
		if (transformations.Count > 0)
		{
			Flash();
			await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout);
		}

		await RzdiyHex040Rune.TryAssembleAsync(owner);
	}
}
