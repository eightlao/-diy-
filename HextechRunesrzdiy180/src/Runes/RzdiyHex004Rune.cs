namespace HextechRunesrzdiy180;

/// <summary>战斗开始时，打出能量涌动，奇数回合结束时，随机对一位队友打出引火</summary>
public sealed partial class RzdiyHex004Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<EnergySurge>(),
		HoverTipFactory.FromCard<Ignition>()
	];
	private bool _startedThisCombat;
	private int _lastIgnitionRound = -1;

	protected override bool IsRoleAllowed(Player player) => IsNetworkMultiplayer() && IsDefectPlayer(player);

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
		await RzdiyHexBatch001_023_Helper.CreateAndAutoPlay<EnergySurge>(Owner, choiceContext);
	}

	public override async Task AfterTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side != Owner.Creature.Side
			|| Owner.Creature.IsDead
			|| Owner.Creature.CombatState is not HextechCombatState combatState
			|| combatState.RoundNumber % 2 != 1
			|| _lastIgnitionRound == combatState.RoundNumber)
		{
			return;
		}

		List<Player> teammates = RzdiyHexBatch001_023_Helper.OtherAlivePlayers(Owner);
		if (teammates.Count == 0)
		{
			return;
		}

		Player teammate = HextechStableRandom.Pick(
			teammates,
			(RunState)Owner.RunState,
			static player => HextechStableRandom.PlayerKey(player),
			"rzdiy-004-ignition",
			combatState.RoundNumber.ToString());
		_lastIgnitionRound = combatState.RoundNumber;
		Flash([teammate.Creature]);
		await RzdiyHexBatch001_023_Helper.CreateAndAutoPlay<Ignition>(Owner, choiceContext, teammate.Creature);
	}
}
