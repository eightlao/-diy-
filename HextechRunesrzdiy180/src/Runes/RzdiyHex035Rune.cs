using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunesrzdiy180;

/// <summary>「偏差认知」（故障机器人）：拾起时，随机将牌组里的 10 张牌变化为带有固有的偏差认知，保留升级等级。</summary>
public sealed class RzdiyHex035Rune : PackHexRune
{
	private const int TransformCount = 10;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<BiasedCognition>()];

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		RunState runState = (RunState)Owner.RunState;
		List<CardTransformation> transformations = HextechStableRandom.PickDistinct(
			Owner.Deck.Cards.Where(static card => card.IsTransformable && card is not BiasedCognition),
			TransformCount,
			runState,
			HextechStableRandom.CardKey,
			"rzdiy035-biased-cognition",
			HextechStableRandom.PlayerKey(Owner),
			runState.CurrentActIndex.ToString(),
			runState.TotalFloor.ToString())
			.Select(card => CardTransformUpgradeHelper.CreateFixedReplacementTransformation(card, runState.CreateCard<BiasedCognition>(Owner)))
			.ToList();
		if (transformations.Count == 0)
		{
			return;
		}

		Flash();
		foreach (CardPileAddResult result in await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout))
		{
			HextechRunesApi.TrackPersistentInnate(result.cardAdded);
			CardCmd.ApplyKeyword(result.cardAdded, CardKeyword.Innate);
		}
	}

	// 战斗里的牌是牌组里那张的副本，副本缺少固有时按牌组里的补上。
	public override Task AfterCardEnteredCombat(CardModel card)
	{
		if (card.Owner == Owner
			&& card.DeckVersion != null
			&& HextechRunesApi.IsPersistentInnateTracked(card.DeckVersion)
			&& !card.Keywords.Contains(CardKeyword.Innate))
		{
			HextechRunesApi.RestorePersistentInnate(card);
		}

		return Task.CompletedTask;
	}
}
