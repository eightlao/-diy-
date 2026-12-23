namespace HextechRunesrzdiy180;

/// <summary>每当你造成未被格挡的伤害时，下回合你的能量+1，每回合至多触发两次。</summary>
public sealed partial class RzdiyHex145Rune : RzdiyHexBatchRune
{
	private const int MaxTriggersPerTurn = 2;
	private int _triggersThisTurn;

	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
	{
		if (Owner.Creature.IsDead
			|| result.UnblockedDamage <= 0
			|| target.Side != CombatSide.Enemy
			|| !IsDamageFromOwner(dealer, cardSource)
			|| !CombatManager.Instance.IsInProgress
			|| Owner.Creature.CombatState == null)
		{
			return;
		}

		EnsureTurnScopedStateCurrent(() => _triggersThisTurn = 0);
		if (!TryConsumeTurnProc(ref _triggersThisTurn, MaxTriggersPerTurn))
		{
			return;
		}

		Flash();
		await PowerCmd.Apply<EnergyNextTurnPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, null);
	}
}
