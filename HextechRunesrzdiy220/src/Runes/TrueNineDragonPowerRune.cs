using System.Numerics;

namespace HextechRunesrzdiy220;

/// <summary>「真·九龙之力」（通用）：战斗开始时，随机将一张兽药加入手牌；每张兽药被消耗后，再随机加入一张本场尚未获得的兽药，直到九种全部获得。</summary>
public sealed class TrueNineDragonPowerRune : PackHexRune
{
	// 次序对应存档里的位掩码，不能调整。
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

	private int _obtainedMask;

	/// <summary>本场战斗已获得的兽药，每种一位。</summary>
	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedNineDragonMask
	{
		get => _obtainedMask;
		set
		{
			_obtainedMask = value & ((1 << Drugs.Length) - 1);
			InvokeDisplayAmountChanged();
		}
	}

	public override bool ShowCounter => true;

	public override int DisplayAmount => IsCanonical ? 0 : BitOperations.PopCount((uint)_obtainedMask);

	protected override IEnumerable<IHoverTip> ExtraHoverTips => Drugs.Select(static drug => HoverTipFactory.FromCard(drug()));

	public override async Task BeforeCombatStart()
	{
		SavedNineDragonMask = 0;
		if (!CombatManager.Instance.IsOverOrEnding)
		{
			await GrantNextDrug("combat-start");
		}
	}

	public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
	{
		if (card is NineDragonVetDrugCardBase && card.Owner == Owner && !Owner.Creature.IsDead)
		{
			await GrantNextDrug("exhaust");
		}
	}

	private async Task GrantNextDrug(string source)
	{
		int[] remaining = Enumerable.Range(0, Drugs.Length)
			.Where(index => (_obtainedMask & (1 << index)) == 0)
			.ToArray();
		if (remaining.Length == 0 || Owner.Creature.CombatState is not { } combatState)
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
			_obtainedMask.ToString());
		SavedNineDragonMask |= 1 << chosen;
		Flash();
		CardModel card = combatState.CreateCard(Drugs[chosen](), Owner);
		await HextechCardGeneration.AddGeneratedCardToCombat(card, PileType.Hand, addedByPlayer: true);
	}
}
