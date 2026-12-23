namespace HextechRunesrzdiy180;

/// <summary>你每消耗一张碎屑，往你的手牌里添加一张迫降或者碰撞轨迹，回合结束时，将一张碎屑加入抽牌堆</summary>
public sealed partial class RzdiyHex084Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<CrashLanding>(),
		HoverTipFactory.FromCard<CollisionCourse>(),
		HoverTipFactory.FromCard<Debris>()
	];
	protected override bool IsRoleAllowed(Player player) => IsRegentPlayer(player);

	private int _exhaustOrdinal;

	public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
	{
		if (card.Owner != Owner
			|| card is not Debris
			|| Owner.Creature.IsDead
			|| Owner.Creature.CombatState is not HextechCombatState combatState
			|| CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}

		int ordinal = _exhaustOrdinal++;
		bool useCrashLanding = HextechStableRandom.Index(
			(RunState)Owner.RunState,
			2,
			"rzdiy-hex084-debris-reward",
			HextechStableRandom.PlayerKey(Owner),
			ordinal.ToString()) == 0;
		CardModel generated = useCrashLanding
			? combatState.CreateCard<CrashLanding>(Owner)
			: combatState.CreateCard<CollisionCourse>(Owner);
		Flash();
		await HextechCardGeneration.AddGeneratedCardToCombat(generated, PileType.Hand, addedByPlayer: true);
	}

	public override async Task BeforeTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side != Owner.Creature.Side
			|| Owner.Creature.IsDead
			|| Owner.Creature.CombatState is not HextechCombatState combatState)
		{
			return;
		}

		CardModel debris = combatState.CreateCard<Debris>(Owner);
		Flash();
		await HextechCardGeneration.AddGeneratedCardToCombat(debris, PileType.Draw, addedByPlayer: true, previewNonHandAdds: false);
	}
}
