using MegaCrit.Sts2.Core.Models.Powers;

namespace HextechRunes;

/// <summary>
/// 炸弹人（通用，黄金）：回合结束时，给予 1 层原版「炸弹」buff（TheBombPower：3 回合后对所有敌人造成 40 点伤害）。
/// 用原版 TheBombPower 而不是自建倒计时：说明文本的括号里明确是「给予一层“炸弹”buff，三回合后造成四十伤害」。
/// 2026-12-23 round155：E28 去掉“奇数回合”，改为每个回合结束都给 1 层；不再用 RoundNumber 去重
/// （额外回合沿用同一 RoundNumber，按它去重会吞掉额外回合的炸弹），改用 PlayerCombatState.TurnNumber 防同一回合重入。
/// </summary>
public sealed class BombardierRune : HextechRelicBase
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
		if (side != Owner.Creature.Side
			|| Owner.Creature.IsDead
			|| Owner.Creature.CombatState == null)
		{
			return;
		}

		int turnNumber = Owner.PlayerCombatState?.TurnNumber ?? -1;
		if (turnNumber >= 0 && _lastBombTurn == turnNumber)
		{
			return;
		}
		_lastBombTurn = turnNumber;
		Flash();
		TheBombPower bomb = await PowerCmd.Apply<TheBombPower>(choiceContext, Owner.Creature, DynamicVars["TurnsPerBomb"].BaseValue, Owner.Creature, null);
		bomb.SetDamage(DynamicVars.Damage.BaseValue);
	}
}
