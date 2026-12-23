namespace HextechRunesrzdiy180;

/// <summary>你每回合第一次对敌人造成伤害时，使其获得其当前生命值5%的中毒</summary>
public sealed partial class RzdiyHex065Rune : RzdiyHexBatchRune
{
	private bool _triggeredThisTurn;

	protected override bool IsRoleAllowed(Player player) => IsSilentPlayer(player);

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DynamicVar("PoisonPercent", 5m)
	];


	// “每回合第一次对敌人造成伤害时”：按持有者自己的回合计，每回合只触发一次（首次造成未格挡伤害的那名敌人）。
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
		if (_triggeredThisTurn)
		{
			return;
		}

		_triggeredThisTurn = true;
		UpdateTurnScopedStateIdentity();
		int poison = FloorToInt(target.CurrentHp * DynamicVars["PoisonPercent"].BaseValue / 100m);
		if (poison <= 0)
		{
			return;
		}

		Flash([target]);
		await PowerCmd.Apply<PoisonPower>(choiceContext, target, poison, Owner.Creature, null);
	}
}
