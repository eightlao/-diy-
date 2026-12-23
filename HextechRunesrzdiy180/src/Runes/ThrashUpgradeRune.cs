using MegaCrit.Sts2.Core.Saves;

namespace HextechRunesrzdiy180;

/// <summary>升级：痛殴（铁甲战士，棱彩）：获得一张痛殴；你的痛殴打出后回到抽牌堆最顶端。</summary>
public sealed class ThrashUpgradeRune : HextechRelicBase
{
	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Thrash>()
	];

	public override bool IsAvailableForPlayer(Player player) => IsIroncladPlayer(player);

	public override async Task AfterObtained()
	{
		Flash();
		CardModel card = Owner.RunState.CreateCard<Thrash>(Owner);
		CardPileAddResult result = await CardPileCmd.Add(card, PileType.Deck);
		SaveManager.Instance.MarkCardAsSeen(card);
		CardCmd.PreviewCardPileAdd(result, 2f);
	}

	// AfterCardPlayedLate 时牌还挂在 Play 牌堆（原版在 Hook 返回后才按 resultLocation 归堆）：
	// 先把它挪到抽牌堆顶，随后原版的 resultLocation 归堆分支会因 card.Pile 已不是 Play 而跳过。
	public override async Task AfterCardPlayedLate(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (Owner.Creature.IsDead
			|| cardPlay.Card is not Thrash thrash
			|| thrash.Owner != Owner
			|| thrash.Pile?.Type != PileType.Play)
		{
			return;
		}

		Flash();
		await CardPileCmd.Add(thrash, PileType.Draw, CardPilePosition.Top, this);
	}
}
