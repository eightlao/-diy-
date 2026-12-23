namespace HextechRunesrzdiy180;

/// <summary>「蛇吞象」（猎人）：每回合第一次对敌人造成未被格挡的伤害时，给予其等同于当前生命值 5% 的中毒。</summary>
public sealed class RzdiyHex065Rune : PackHexRune
{
	private bool _triggeredThisTurn;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DynamicVar("PoisonPercent", 5m)
	];

	public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
	{
		if (Owner.Creature.IsDead
			|| target.Side != CombatSide.Enemy
			|| result.UnblockedDamage <= 0
			|| !IsDamageFromOwner(dealer, cardSource))
		{
			return;
		}

		EnsureTurnScopedStateCurrent(() => _triggeredThisTurn = false);
		if (!TryConsumeTurnProc(ref _triggeredThisTurn))
		{
			return;
		}

		int poison = FloorToInt(target.CurrentHp * DynamicVars["PoisonPercent"].BaseValue / 100m);
		if (poison > 0)
		{
			Flash([target]);
			await PowerCmd.Apply<PoisonPower>(choiceContext, target, poison, Owner.Creature, null);
		}
	}
}
