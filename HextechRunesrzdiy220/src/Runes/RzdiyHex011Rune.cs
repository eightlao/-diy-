using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Saves;

namespace HextechRunesrzdiy220;

/// <summary>「裂变」（通用）：拾起时选择任意张牌，每张变化为 2 张相同的随机同稀有度牌。</summary>
public sealed class RzdiyHex011Rune : PackHexRune
{
	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		List<CardModel> candidates = Owner.Deck.Cards
			.Where(card => card.IsTransformable && GetReplacementOptions(card).Count > 0)
			.ToList();
		if (candidates.Count == 0)
		{
			return;
		}

		IEnumerable<CardModel> selected = await CardSelectCmd.FromDeckGeneric(
			Owner,
			new CardSelectorPrefs(CardSelectorPrefs.TransformSelectionPrompt, 0, candidates.Count)
			{
				Cancelable = true,
				RequireManualConfirmation = true
			},
			candidates.Contains);
		List<CardTransformation> transformations = selected.Select(CreateTransformation).ToList();
		if (transformations.Count == 0)
		{
			return;
		}

		Flash();
		foreach (CardPileAddResult result in await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout))
		{
			CardModel copy = Owner.RunState.CreateCard(result.cardAdded.CanonicalInstance, Owner);
			CardTransformUpgradeHelper.PreserveUpgradeLevel(result.cardAdded, copy);
			SaveManager.Instance.MarkCardAsSeen(copy);
			await CardPileCmd.Add(copy, PileType.Deck);
		}
	}

	// 不用本体的 CreateStableOptionTransformation：它只接受普通、罕见、稀有的候选，初始牌等其他稀有度会没有结果。
	private CardTransformation CreateTransformation(CardModel card, int index)
	{
		CardModel picked = HextechStableRandom.Pick(
			GetReplacementOptions(card),
			(RunState)Owner.RunState,
			HextechStableRandom.CardKey,
			"rzdiy-011-fission",
			HextechStableRandom.PlayerKey(Owner),
			index.ToString(),
			HextechStableRandom.CardKey(card));
		return CardTransformUpgradeHelper.CreateFixedReplacementTransformation(card, Owner.RunState.CreateCard(picked, Owner));
	}

	/// <summary>本职业卡池和无色牌池里与原牌同稀有度的其他牌。</summary>
	private List<CardModel> GetReplacementOptions(CardModel original)
	{
		return new CardPoolModel[] { Owner.Character.CardPool, ModelDb.CardPool<ColorlessCardPool>() }
			.SelectMany(pool => pool.GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint))
			.Where(card => card.Rarity == original.Rarity && card.Id != original.Id)
			.Distinct()
			.ToList();
	}
}
