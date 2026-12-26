namespace HextechRunesrzdiy220;

/// <summary>
/// 「幸运方块」（通用，由三件「古怪的」合成）：每当自己生成一张牌时，将其升级，
/// 并随机获得一张地狱之刃+、声东击西+或白噪声+，放入手牌、抽牌堆或弃牌堆。
/// </summary>
public sealed class RzdiyHex040Rune : PackHexRune
{
	// 额外获得的牌也算生成，不再触发一轮。
	private static readonly HextechScopedDepthGuard BonusGenerationGuard = new();

	private int _generationOrdinal;

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedGenerationOrdinal
	{
		get => _generationOrdinal;
		set => _generationOrdinal = Math.Max(0, value);
	}

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<InfernalBlade>(upgrade: true),
		HoverTipFactory.FromCard<Distraction>(upgrade: true),
		HoverTipFactory.FromCard<WhiteNoise>(upgrade: true)
	];

	/// <summary>同时持有武器匣、破背包和旧机箱时，移除三件并获得幸运方块。</summary>
	internal static async Task TryAssembleAsync(Player player)
	{
		if (player.GetRelic<RzdiyHex040Rune>() != null
			|| player.GetRelic<RzdiyHex037Rune>() is not { } weaponCase
			|| player.GetRelic<RzdiyHex038Rune>() is not { } backpack
			|| player.GetRelic<RzdiyHex039Rune>() is not { } computerCase)
		{
			return;
		}

		await RelicCmd.Remove(weaponCase);
		await RelicCmd.Remove(backpack);
		await RelicCmd.Remove(computerCase);
		await RelicCmd.Obtain<RzdiyHex040Rune>(player);
	}

	public override Task BeforeCombatStart()
	{
		_generationOrdinal = 0;
		return Task.CompletedTask;
	}

	// 敌人塞给玩家的状态牌没有生成者，不算玩家生成的。
	public override async Task AfterCardGeneratedForCombat(CardModel card, Player? creator)
	{
		if (BonusGenerationGuard.IsActive
			|| creator != Owner
			|| card.Owner != Owner
			|| Owner.Creature.IsDead
			|| Owner.Creature.CombatState is not { } combatState)
		{
			return;
		}

		await BonusGenerationGuard.RunAsync(async () =>
		{
			UpgradedCards.UpgradeToMax(card);

			string round = combatState.RoundNumber.ToString();
			string ordinal = _generationOrdinal++.ToString();
			CardModel bonus = RollOneOfThree("rzdiy040-bonus-card", round, ordinal, card) switch
			{
				0 => UpgradedCards.CreateForCombat<InfernalBlade>(Owner),
				1 => UpgradedCards.CreateForCombat<Distraction>(Owner),
				_ => UpgradedCards.CreateForCombat<WhiteNoise>(Owner)
			};
			PileType pile = RollOneOfThree("rzdiy040-bonus-pile", round, ordinal, card) switch
			{
				0 => PileType.Hand,
				1 => PileType.Draw,
				_ => PileType.Discard
			};
			Flash();
			await HextechCardGeneration.AddGeneratedCardToCombat(bonus, pile, addedByPlayer: true);
		});
	}

	private int RollOneOfThree(string salt, string round, string ordinal, CardModel generated)
	{
		return HextechStableRandom.Index(
			(RunState)Owner.RunState,
			3,
			salt,
			HextechStableRandom.PlayerKey(Owner),
			round,
			ordinal,
			generated.Id.Entry);
	}
}
