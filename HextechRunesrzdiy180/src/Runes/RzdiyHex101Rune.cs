namespace HextechRunesrzdiy180;

/// <summary>「耀变结晶」（通用）：每回合额外获得 1 点能量；战斗结束时受到 15 点伤害，可以用格挡抵挡。</summary>
public sealed class RzdiyHex101Rune : PackHexRune
{
	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DynamicVar("CombatEndDamage", 15m),
		new EnergyVar(1)
	];

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return player == Owner ? amount + DynamicVars.Energy.BaseValue : amount;
	}

	// 不能放到 AfterCombatVictory：原版在两者之间清空玩家的格挡，那时伤害已经挡不住了。
	public override async Task AfterCombatEnd(CombatRoom room)
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		Flash([Owner.Creature]);
		await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), Owner.Creature, DynamicVars["CombatEndDamage"].BaseValue, ValueProp.Unpowered, null, null);
	}
}
