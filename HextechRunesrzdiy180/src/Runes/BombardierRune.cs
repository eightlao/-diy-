namespace HextechRunesrzdiy180;

/// <summary>「炸弹人」（通用）：回合结束时获得 1 层炸弹（3 回合后对所有敌人造成 40 点伤害）。</summary>
public sealed class BombardierRune : PackHexRune
{
	private int _lastBombTurn = -1;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DynamicVar("TurnsPerBomb", 3m),
		new DamageVar(40m, ValueProp.Unpowered)
	];

	public override Task BeforeCombatStart()
	{
		_lastBombTurn = -1;
		return Task.CompletedTask;
	}

	public override async Task AfterTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		// 同一回合只给一次。额外回合的 RoundNumber 不变，要按玩家自己的回合数判断。
		if (side != Owner.Creature.Side
			|| Owner.Creature.IsDead
			|| Owner.PlayerCombatState is not { TurnNumber: var turn }
			|| turn == _lastBombTurn)
		{
			return;
		}

		_lastBombTurn = turn;
		Flash();
		if (await PowerCmd.Apply<TheBombPower>(choiceContext, Owner.Creature, DynamicVars["TurnsPerBomb"].BaseValue, Owner.Creature, null) is { } bomb)
		{
			bomb.SetDamage(DynamicVars.Damage.BaseValue);
		}
	}
}
