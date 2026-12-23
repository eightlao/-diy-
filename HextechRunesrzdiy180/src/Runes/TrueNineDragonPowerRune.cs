namespace HextechRunesrzdiy180;

/// <summary>
/// 真.九龙之力（通用，黄金）：战斗开始时随机获得一张兽药；每张兽药消耗后，随机获得一张尚未获得的兽药，
/// 直到九种全部获得（按场重置；已获得集合用 9-bit SavedProperty 记录）。
/// </summary>
public sealed class TrueNineDragonPowerRune : HextechRelicBase
{
	private static readonly Func<CardModel>[] Drugs =
	[
		ModelDb.Card<QunbolongCard>,
		ModelDb.Card<QunbolongAcetateCard>,
		ModelDb.Card<MetenoloneCard>,
		ModelDb.Card<StanozololCard>,
		ModelDb.Card<TrestoloneCard>,
		ModelDb.Card<OralMetenoloneCard>,
		ModelDb.Card<OxandroloneCard>,
		ModelDb.Card<OxymetholoneCard>,
		ModelDb.Card<WinstrolCard>
	];

	private int _mask;

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedNineDragonMask
	{
		get => _mask;
		set
		{
			_mask = value & 0x1FF;
			InvokeDisplayAmountChanged();
		}
	}

	public override bool ShowCounter => true;

	public override int DisplayAmount => IsCanonical ? 0 : System.Numerics.BitOperations.PopCount((uint)_mask);

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		.. Drugs.Select(static drug => HoverTipFactory.FromCard(drug()))
	];

	public override async Task BeforeCombatStart()
	{
		SavedNineDragonMask = 0;
		if (Owner.PlayerCombatState == null
			|| CombatManager.Instance.IsOverOrEnding
			|| Owner.Creature.CombatState is not HextechCombatState combatState)
		{
			return;
		}

		Flash();
		await GrantNextDrug(combatState, "combat-start");
	}

	public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
	{
		if (card.Owner != Owner
			|| card is not NineDragonVetDrugCardBase
			|| Owner.Creature.IsDead
			|| Owner.Creature.CombatState is not HextechCombatState combatState)
		{
			return;
		}

		await GrantNextDrug(combatState, "exhaust");
	}

	private async Task GrantNextDrug(HextechCombatState combatState, string source)
	{
		int[] remaining = Enumerable.Range(0, Drugs.Length)
			.Where(index => (_mask & (1 << index)) == 0)
			.ToArray();
		if (remaining.Length == 0)
		{
			return;
		}

		int chosen = HextechStableRandom.Pick(
			remaining,
			(RunState)Owner.RunState,
			static index => index.ToString(),
			"true-nine-dragon",
			HextechStableRandom.PlayerKey(Owner),
			source,
			_mask.ToString());
		SavedNineDragonMask |= 1 << chosen;
		Flash();
		CardModel card = combatState.CreateCard(Drugs[chosen](), Owner);
		await HextechCardGeneration.AddGeneratedCardToCombat(card, PileType.Hand, addedByPlayer: true);
	}
}
