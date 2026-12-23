using MegaCrit.Sts2.Core.Models.Powers;

namespace HextechRunes;

/// <summary>
/// 炸弹人（通用，黄金）：奇数回合结束时，给予 1 层原版「炸弹」buff（TheBombPower：3 回合后对所有敌人造成 40 点伤害）。
/// 用原版 TheBombPower 而不是自建倒计时：说明文本的括号里明确是「给予一层“炸弹”buff，三回合后造成四十伤害」。
/// 奇数回合用 CombatState.RoundNumber % 2 == 1（与 004 的奇数回合判定同口径）；_lastBombRound 防同一回合重复给层。
/// </summary>
public sealed class BombardierRune : HextechRelicBase
{
	private int _lastBombRound = -1;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DynamicVar("TurnsPerBomb", 3m),
		new DamageVar(40m, ValueProp.Unpowered)
	];

	public override Task BeforeCombatStart()
	{
		_lastBombRound = -1;
		return Task.CompletedTask;
	}

	public override async Task AfterTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side != Owner.Creature.Side
			|| Owner.Creature.IsDead
			|| Owner.Creature.CombatState is not HextechCombatState combatState
			|| combatState.RoundNumber % 2 != 1
			|| _lastBombRound == combatState.RoundNumber)
		{
			return;
		}

		_lastBombRound = combatState.RoundNumber;
		Flash();
		TheBombPower bomb = await PowerCmd.Apply<TheBombPower>(choiceContext, Owner.Creature, DynamicVars["TurnsPerBomb"].BaseValue, Owner.Creature, null);
		bomb.SetDamage(DynamicVars.Damage.BaseValue);
	}
}
