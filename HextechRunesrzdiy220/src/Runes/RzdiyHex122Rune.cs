using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Saves;

namespace HextechRunesrzdiy220;

/// <summary>「魔方」（通用）：能量上限增加 1 点。拾起时将普通、罕见、稀有牌各一张加入牌组；它们带有永恒，并在每场战斗结束后变化为同稀有度的其他牌。</summary>
public sealed class RzdiyHex122Rune : PackHexRune
{
	private const float PreviewSeconds = 2f;

	private static readonly CardRarity[] Rarities = [CardRarity.Common, CardRarity.Uncommon, CardRarity.Rare];

	/// <summary>这几张牌的特征值。存档里的牌没有编号，只能按名称、升级次数和加入牌组的楼层认出。</summary>
	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int[] SavedCardHashes { get; set; } = [];

	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new EnergyVar(1)
	];

	public override async Task AfterObtained()
	{
		List<CardPileAddResult> results = [];
		for (int i = 0; i < Rarities.Length; i++)
		{
			if (PickCard(Rarities[i], null, "grant", i) is not { } canonical)
			{
				continue;
			}

			CardModel card = Owner.RunState.CreateCard(canonical, Owner);
			CardPileAddResult result = await CardPileCmd.Add(card, PileType.Deck);
			CardCmd.ApplyKeyword(result.cardAdded, CardKeyword.Eternal);
			SaveManager.Instance.MarkCardAsSeen(card);
			results.Add(result);
		}

		if (results.Count > 0)
		{
			SavedCardHashes = CanonicalHashes(results.Select(static result => HashCard(result.cardAdded)));
			Flash();
			CardCmd.PreviewCardPileAdd(results, PreviewSeconds);
		}
	}

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return player == Owner ? amount + DynamicVars.Energy.BaseValue : amount;
	}

	public override async Task AfterCombatEnd(CombatRoom room)
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		List<CardTransformation> transformations = CreateTransformations();
		if (transformations.Count == 0)
		{
			return;
		}

		Flash();
		List<CardModel> added = (await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout))
			.Select(static result => result.cardAdded)
			.ToList();
		foreach (CardModel card in added)
		{
			CardCmd.ApplyKeyword(card, CardKeyword.Eternal);
		}

		if (added.Count > 0)
		{
			SavedCardHashes = CanonicalHashes(added.Select(HashCard));
		}
	}

	private List<CardTransformation> CreateTransformations()
	{
		List<CardModel> remaining = Owner.Deck.Cards.ToList();
		List<CardTransformation> transformations = [];
		for (int i = 0; i < SavedCardHashes.Length; i++)
		{
			int hash = SavedCardHashes[i];
			if (remaining.FirstOrDefault(candidate => MatchesSavedHash(candidate, hash)) is not { } card)
			{
				continue;
			}

			// 原版不允许变化牌组里的永恒牌，这里先移除永恒，变化后再给新牌加上。
			bool isEternal = card.Keywords.Contains(CardKeyword.Eternal);
			if ((!card.IsTransformable && !isEternal) || PickCard(card.Rarity, card, "rotate", i) is not { } canonical)
			{
				continue;
			}

			if (isEternal)
			{
				CardCmd.RemoveKeyword(card, CardKeyword.Eternal);
			}

			remaining.Remove(card);
			transformations.Add(new CardTransformation(card, Owner.RunState.CreateCard(canonical, Owner)));
		}

		return transformations;
	}

	private CardModel? PickCard(CardRarity rarity, CardModel? exclude, string phase, int ordinal)
	{
		List<CardModel> pool = BuildStableCombatGenerationPool(
			Owner.Character.CardPool
				.GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint)
				.Where(card => card.Rarity == rarity && card.IsAllowedInRun(Owner.RunState) && card.Id != exclude?.Id));
		return pool.Count == 0
			? null
			: HextechStableRandom.Pick(
				pool,
				(RunState)Owner.RunState,
				HextechStableRandom.CardKey,
				"rdiy-122",
				phase,
				ordinal.ToString(),
				HextechStableRandom.PlayerKey(Owner),
				Owner.RunState.TotalFloor.ToString());
	}

	// 存档字段会进入联机校验和：排序成规范数组，避免“同一组牌、不同遍历顺序”被当成状态差异。
	// 匹配逻辑只按哈希相等查找，不依赖数组顺序。
	private static int[] CanonicalHashes(IEnumerable<int> hashes)
	{
		int[] result = hashes.ToArray();
		Array.Sort(result);
		return result;
	}

	// FNV-1a。结果写入存档，算法不能改。
	private static int HashCard(CardModel card)
	{
		return HashCard(card.Id.Entry, card.CurrentUpgradeLevel, card.FloorAddedToDeck ?? 0);
	}

	private static int HashCard(string entry, int upgradeLevel, int floorAddedToDeck)
	{
		const uint prime = 16777619;
		unchecked
		{
			uint hash = 2166136261;
			foreach (char ch in entry)
			{
				hash = (hash ^ ch) * prime;
			}

			hash = (hash ^ (uint)upgradeLevel) * prime;
			hash = (hash ^ (uint)floorAddedToDeck) * prime;
			return (int)hash;
		}
	}

	// 牌被敲过（升级）后 CurrentUpgradeLevel 变了，SavedCardHashes 里的旧哈希就对不上 → 逐级试算匹配
	// （ID 与 FloorAddedToDeck 不变）。否则「敲过的魔方牌」在战斗结束后不会变化。
	private static bool MatchesSavedHash(CardModel card, int hash)
	{
		if (HashCard(card) == hash)
		{
			return true;
		}

		string entry = card.Id.Entry;
		int floor = card.FloorAddedToDeck ?? 0;
		for (int level = 0; level <= 20; level++)
		{
			if (level != card.CurrentUpgradeLevel && HashCard(entry, level, floor) == hash)
			{
				return true;
			}
		}

		return false;
	}
}
