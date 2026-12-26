namespace HextechRunesrzdiy220;

/// <summary>「唤星」（储君）：每消耗一张碎屑，随机将一张迫降或碰撞轨迹加入手牌；回合结束时，将一张碎屑加入抽牌堆。</summary>
public sealed class RzdiyHex084Rune : PackHexRune
{
	private int _exhaustOrdinal;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<CrashLanding>(),
		HoverTipFactory.FromCard<CollisionCourse>(),
		HoverTipFactory.FromCard<Debris>()
	];

	public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
	{
		if (card is not Debris
			|| card.Owner != Owner
			|| Owner.Creature.IsDead
			|| CombatManager.Instance.IsOverOrEnding
			|| Owner.Creature.CombatState is not { } combatState)
		{
			return;
		}

		int choice = HextechStableRandom.Index(
			(RunState)Owner.RunState,
			2,
			"rzdiy-hex084-debris-reward",
			HextechStableRandom.PlayerKey(Owner),
			_exhaustOrdinal++.ToString());
		CardModel generated = choice == 0
			? combatState.CreateCard<CrashLanding>(Owner)
			: combatState.CreateCard<CollisionCourse>(Owner);
		Flash();
		await HextechCardGeneration.AddGeneratedCardToCombat(generated, PileType.Hand, addedByPlayer: true);
	}

	public override async Task BeforeTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side != Owner.Creature.Side || Owner.Creature.IsDead || Owner.Creature.CombatState is not { } combatState)
		{
			return;
		}

		Flash();
		await HextechCardGeneration.AddGeneratedCardToCombat(combatState.CreateCard<Debris>(Owner), PileType.Draw, addedByPlayer: true, previewNonHandAdds: false);
	}
}
