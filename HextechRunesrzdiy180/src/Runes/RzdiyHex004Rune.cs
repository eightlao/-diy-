namespace HextechRunesrzdiy180;

/// <summary>「最佳队友」（故障机器人，联机）：每场战斗的第一个回合开始时打出能量涌动；奇数回合结束时，随机对一名队友打出引火。</summary>
public sealed class RzdiyHex004Rune : PackHexRune, IMultiplayerOnlyHex
{
	private bool _startedThisCombat;
	private int _lastIgnitionRound = -1;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<EnergySurge>(),
		HoverTipFactory.FromCard<Ignition>()
	];

	public override Task BeforeCombatStart()
	{
		_startedThisCombat = false;
		_lastIgnitionRound = -1;
		return Task.CompletedTask;
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (_startedThisCombat || player != Owner || Owner.Creature.IsDead || Owner.Creature.CombatState == null)
		{
			return;
		}

		_startedThisCombat = true;
		Flash();
		await AutoPlay.PlayGeneratedAsync<EnergySurge>(Owner, choiceContext);
	}

	public override async Task AfterTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		// 额外回合不推进轮数，同一轮只打出一次。
		if (side != Owner.Creature.Side
			|| Owner.Creature.IsDead
			|| Owner.Creature.CombatState is not { } combatState
			|| combatState.RoundNumber % 2 != 1
			|| _lastIgnitionRound == combatState.RoundNumber)
		{
			return;
		}

		List<Player> teammates = AutoPlay.GetOtherAlivePlayers(Owner);
		if (teammates.Count == 0)
		{
			return;
		}

		_lastIgnitionRound = combatState.RoundNumber;
		Creature teammate = HextechStableRandom.Pick(
			teammates,
			(RunState)Owner.RunState,
			HextechStableRandom.PlayerKey,
			"rzdiy-004-ignition",
			combatState.RoundNumber.ToString()).Creature;
		Flash([teammate]);
		await AutoPlay.PlayGeneratedAsync<Ignition>(Owner, choiceContext, teammate);
	}
}
