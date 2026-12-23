namespace HextechRunesrzdiy180;

/// <summary>「能量汲取」（通用）：你对敌人造成未被格挡的伤害时，下回合获得 1 点能量，每回合最多触发 2 次。</summary>
public sealed class RzdiyHex145Rune : PackHexRune
{
	private const int MaxTriggersPerTurn = 2;

	private int _triggersThisTurn;

	public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
	{
		if (Owner.Creature.IsDead
			|| result.UnblockedDamage <= 0
			|| target.Side != CombatSide.Enemy
			|| !IsDamageFromOwner(dealer, cardSource)
			|| !CombatManager.Instance.IsInProgress)
		{
			return;
		}

		EnsureTurnScopedStateCurrent(() => _triggersThisTurn = 0);
		if (TryConsumeTurnProc(ref _triggersThisTurn, MaxTriggersPerTurn))
		{
			Flash();
			await PowerCmd.Apply<EnergyNextTurnPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, null);
		}
	}
}
