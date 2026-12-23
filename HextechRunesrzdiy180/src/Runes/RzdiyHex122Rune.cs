using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Saves;

namespace HextechRunesrzdiy180;

/// <summary>能量上限加一，将三张不同稀有度的随机牌加入卡组，这些牌附带永恒并且每场战斗结束后都会变化（变化不受永恒影响）</summary>
public sealed partial class RzdiyHex122Rune : RzdiyHexBatchRune
{
	private static readonly CardRarity[] RotatingRarities = [CardRarity.Common, CardRarity.Uncommon, CardRarity.Rare];

	private int[] _savedCardHashes = [];

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int[] SavedCardHashes
	{
		get => _savedCardHashes;
		set => _savedCardHashes = value ?? [];
	}

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new EnergyVar(1)
	];

	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return player == Owner ? amount + DynamicVars.Energy.BaseValue : amount;
	}

	public override async Task AfterObtained()
	{
		List<CardPileAddResult> results = [];
		List<int> hashes = [];
		for (int i = 0; i < RotatingRarities.Length; i++)
		{
			CardModel? canonical = PickCardOfRarity(RotatingRarities[i], null, "grant", i);
			if (canonical == null)
			{
				continue;
			}

			CardModel card = Owner.RunState.CreateCard(canonical, Owner);
			CardPileAddResult result = await CardPileCmd.Add(card, PileType.Deck);
			CardCmd.ApplyKeyword(result.cardAdded, CardKeyword.Eternal);
			SaveManager.Instance.MarkCardAsSeen(card);
			results.Add(result);
			hashes.Add(HashCard(result.cardAdded));
		}

		if (hashes.Count > 0)
		{
			SavedCardHashes = hashes.ToArray();
			Flash();
			CardCmd.PreviewCardPileAdd(results, 2f);
		}
	}

	public override async Task AfterCombatEnd(CombatRoom room)
	{
		if (Owner.Creature.IsDead || _savedCardHashes.Length == 0)
		{
			return;
		}

		List<CardModel> deck = Owner.Deck.Cards.ToList();
		HashSet<CardModel> used = new(ReferenceEqualityComparer.Instance);
		List<CardTransformation> transformations = [];
		for (int i = 0; i < _savedCardHashes.Length; i++)
		{
			int hash = _savedCardHashes[i];
			CardModel? card = deck.FirstOrDefault(candidate => !used.Contains(candidate) && HashCard(candidate) == hash);
			if (card == null)
			{
				continue;
			}

			// 三张牌附带永恒；原版 IsTransformable 对牌组中的永恒牌返回 false。
			// 这是本符文自己的“战斗结束变化”，不受永恒影响：临时摘掉永恒，换完牌再给新牌补回。
			bool hadEternal = card.Keywords.Contains(CardKeyword.Eternal);
			if (!card.IsTransformable && !hadEternal)
			{
				continue;
			}

			CardModel? canonical = PickCardOfRarity(card.Rarity, card, "rotate", i);
			if (canonical == null)
			{
				continue;
			}

			if (hadEternal)
			{
				CardCmd.RemoveKeyword(card, CardKeyword.Eternal);
			}

			used.Add(card);
			transformations.Add(new CardTransformation(card, Owner.RunState.CreateCard(canonical, Owner)));
		}

		if (transformations.Count == 0)
		{
			return;
		}

		Flash();
		IEnumerable<CardPileAddResult> results = await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout);
		foreach (CardPileAddResult result in results)
		{
			if (result.cardAdded != null)
			{
				CardCmd.ApplyKeyword(result.cardAdded, CardKeyword.Eternal);
			}
		}

		List<int> newHashes = results
			.Where(static result => result.cardAdded != null)
			.Select(static result => HashCard(result.cardAdded))
			.ToList();
		if (newHashes.Count > 0)
		{
			SavedCardHashes = newHashes.ToArray();
		}
	}

	private CardModel? PickCardOfRarity(CardRarity rarity, CardModel? exclude, string phase, int ordinal)
	{
		List<CardModel> pool = BuildStableCombatGenerationPool(
			Owner.Character.CardPool
				.GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint)
				.Where(card => card.Rarity == rarity
					&& card.IsAllowedInRun(Owner.RunState)
					&& (exclude == null || !card.Id.Equals(exclude.Id))));
		if (pool.Count == 0)
		{
			return null;
		}

		return HextechStableRandom.Pick(
			pool,
			(RunState)Owner.RunState,
			HextechStableRandom.CardKey,
			"rdiy-122",
			phase,
			ordinal.ToString(),
			HextechStableRandom.PlayerKey(Owner),
			Owner.RunState.TotalFloor.ToString());
	}

	private static int HashCard(CardModel card)
	{
		unchecked
		{
			uint hash = 2166136261;
			foreach (char ch in card.Id.Entry)
			{
				hash ^= ch;
				hash *= 16777619;
			}

			hash ^= (uint)card.CurrentUpgradeLevel;
			hash *= 16777619;
			hash ^= (uint)card.FloorAddedToDeck;
			hash *= 16777619;
			return (int)hash;
		}
	}
}
