using MegaCrit.Sts2.Core.Saves;

namespace HextechRunesrzdiy180;

/// <summary>「升级：痛殴」（战士）：拾起时获得一张痛殴；你的痛殴打出后回到抽牌堆顶。</summary>
public sealed class ThrashUpgradeRune : PackHexRune
{
	private const float PreviewSeconds = 2f;

	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new CardsVar(1)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Thrash>()
	];

	public override async Task AfterObtained()
	{
		Flash();
		CardModel card = Owner.RunState.CreateCard<Thrash>(Owner);
		CardPileAddResult result = await CardPileCmd.Add(card, PileType.Deck);
		SaveManager.Instance.MarkCardAsSeen(card);
		CardCmd.PreviewCardPileAdd(result, PreviewSeconds);
	}

	// 此时牌还在打出区，原版要等这个 Hook 返回后才归堆，并且只处理仍在打出区的牌，所以先移走就不会再进弃牌堆。
	public override async Task AfterCardPlayedLate(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Card is not Thrash thrash
			|| thrash.Owner != Owner
			|| thrash.Pile?.Type != PileType.Play
			|| Owner.Creature.IsDead)
		{
			return;
		}

		Flash();
		await CardPileCmd.Add(thrash, PileType.Draw, CardPilePosition.Top, this);
	}
}
