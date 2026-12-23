using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Saves;

namespace HextechRunesrzdiy180;

/// <summary>从牌组中移除2张牌，随机获得2张无色牌</summary>
public sealed partial class RzdiyHex087Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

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

		await GrantRandomColorlessCards(ColorlessCount);
	}

	private async Task GrantRandomColorlessCards(int count)
	{
		List<CardModel> pool = ModelDb.CardPool<ColorlessCardPool>()
			.GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint)
			.Where(static card => card.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare)
			.Where(static card => card.CanBeGeneratedByModifiers)
			.DistinctBy(static card => card.Id)
			.OrderBy(static card => card.Id.Entry, StringComparer.Ordinal)
			.ToList();
		if (pool.Count == 0)
		{
			return;
		}

		List<CardModel> picked = HextechStableRandom.PickDistinct(
			pool,
			count,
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
