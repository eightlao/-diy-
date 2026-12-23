namespace HextechRunesrzdiy180;

/// <summary>所有人每攻击一次持有易伤的敌人，其本回合失去两点力量</summary>
public sealed partial class RzdiyHex127Rune : RzdiyHexBatchRune
{
	private const decimal StrengthLoss = 2m;

	protected override bool IsRoleAllowed(Player player) => IsNetworkMultiplayer();

	public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
	{
		if (Owner.Creature.IsDead
			|| target == null
			|| target.Side != CombatSide.Enemy
			|| dealer?.Side != CombatSide.Player
			|| !props.IsPoweredAttack()
			|| target.GetPowerAmount<VulnerablePower>() <= 0)
		{
			return;
		}

		Flash([target]);
		await PowerCmd.Apply<RzdiyHex127TemporaryStrengthPower>(choiceContext, target, StrengthLoss, Owner.Creature, null);
	}
}
