namespace HextechRunesrzdiy220;

/// <summary>「撵轧」（通用，联机）：任何玩家每次攻击带有易伤的敌人，该敌人本回合失去 2 点力量。</summary>
public sealed class RzdiyHex127Rune : PackHexRune, IMultiplayerOnlyHex
{
	private const decimal StrengthLoss = 2m;

	public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
	{
		if (Owner.Creature.IsDead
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
