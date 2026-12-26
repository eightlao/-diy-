using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Saves;

namespace HextechRunesrzdiy220;

/// <summary>「纯洁」（通用）：拾起时，从牌组中移除 2 张牌，再随机获得 2 张无色牌。</summary>
public sealed class RzdiyHex087Rune : PackHexRune
{
	private const int RemoveCount = 2;
	private const int ColorlessCount = 2;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		CardSelectorPrefs prefs = new(CardSelectorPrefs.RemoveSelectionPrompt, RemoveCount);
		List<CardModel> removed = (await CardSelectCmd.FromDeckForRemoval(Owner, prefs)).ToList();
		if (removed.Count > 0)
		{
			Flash();
			foreach (CardModel card in removed)
			{
				await CardPileCmd.RemoveFromDeck(card);
			}
		}

		await AddRandomColorlessCards();
	}

	private async Task AddRandomColorlessCards()
	{
		IEnumerable<CardModel> pool = ModelDb.CardPool<ColorlessCardPool>()
			.GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint)
			.Where(static card => card.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare && card.CanBeGeneratedByModifiers)
			.DistinctBy(static card => card.Id);
		List<CardModel> picked = HextechStableRandom.PickDistinct(
			pool,
			ColorlessCount,
			(RunState)Owner.RunState,
			HextechStableRandom.CardKey,
			"rzdiy-hex087-colorless",
			HextechStableRandom.PlayerKey(Owner));
		List<CardPileAddResult> results = [];
		foreach (CardModel canonical in picked)
		{
			CardModel card = Owner.RunState.CreateCard(canonical, Owner);
			results.Add(await CardPileCmd.Add(card, PileType.Deck));
			SaveManager.Instance.MarkCardAsSeen(card);
		}

		if (results.Count > 0)
		{
			CardCmd.PreviewCardPileAdd(results, 2f);
		}
	}
}
