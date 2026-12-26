namespace HextechRunesrzdiy220;

/// <summary>「五重战神」的「残暴」（StS1 Brutality）：回合开始时失去 1 点生命，抽 1 张牌。</summary>
public sealed class RzdiyBrutalityPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Single;

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player.Creature != Owner || Owner.IsDead)
		{
			return;
		}

		await CreatureCmd.Damage(choiceContext, Owner, 1m, ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, null, null);
		await CardPileCmd.Draw(choiceContext, 1m, player);
	}
}

/// <summary>「五重战神」的「研习」（StS1 Study）：回合结束时将一张洞察加入抽牌堆。</summary>
public sealed class RzdiyStudyPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Single;

	public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side != CombatSide.Player || Owner.IsDead || Owner.Player is not { } player || Owner.CombatState is not { } combatState)
		{
			return;
		}

		CardModel insight = combatState.CreateCard<RzdiyInsightCard>(player);
		await CardPileCmd.Add(insight, PileType.Draw);
	}
}
