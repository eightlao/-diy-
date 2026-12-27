namespace HextechRunesrzdiy220;

/// <summary>「蛇吞象」（猎人）：每回合第一次对敌人造成伤害时，给予其等同于当前生命值 10% 的中毒（含被格挡的伤害）。</summary>
public sealed class RzdiyHex065Rune : PackHexRune
{
	private bool _triggeredThisTurn;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DynamicVar("PoisonPercent", 10m)
	];

	// round183：E97「对敌人造成伤害」包含被格挡的伤害（旧 H 多写了「未被格挡」）→ 改按 TotalDamage（格挡+未格挡）判断。
	public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
	{
		if (Owner.Creature.IsDead
			|| target.Side != CombatSide.Enemy
			|| result.TotalDamage <= 0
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
