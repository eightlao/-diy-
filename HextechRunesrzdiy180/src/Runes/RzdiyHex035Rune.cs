using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunesrzdiy180;

/// <summary>随机将你的十张牌变化为带有固有的认知偏差</summary>
public sealed partial class RzdiyHex035Rune : RzdiyHexBatchRune
{
	private const int TransformCount = 10;

	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<BiasedCognition>()
	];

	protected override bool IsRoleAllowed(Player player) => IsDefectPlayer(player);

	public override async Task AfterObtained()
	{
		List<CardModel> candidates = Owner.Deck.Cards
			.Where(static card => card.IsTransformable && card is not BiasedCognition)
			.ToList();
		if (candidates.Count == 0)
		{
			return;
		}

		RunState runState = (RunState)Owner.RunState;
		List<CardModel> selected = HextechStableRandom.PickDistinct(
			candidates,
			Math.Min(TransformCount, candidates.Count),
			runState,
			HextechStableRandom.CardKey,
			"rzdiy035-biased-cognition",
			HextechStableRandom.PlayerKey(Owner),
			runState.CurrentActIndex.ToString(),
			runState.TotalFloor.ToString());
		List<CardTransformation> transformations = selected
			.Select(card => CardTransformUpgradeHelper.CreateFixedReplacementTransformation(
				card,
				Owner.RunState.CreateCard<BiasedCognition>(Owner)))
			.ToList();
		Flash();
		IEnumerable<CardPileAddResult> results = await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout);
		foreach (CardPileAddResult result in results)
		{
			CardModel transformed = result.cardAdded;
			// round141：Transform 失败分支的 cardAdded 可能为 null（036 同样判空），不能把 null 传给 Track/ApplyKeyword。
			if (transformed == null) continue;
			HextechRunesApi.TrackPersistentInnate(transformed);
			CardCmd.ApplyKeyword(transformed, CardKeyword.Innate);
		}
	}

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
