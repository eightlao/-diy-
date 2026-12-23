namespace HextechRunesrzdiy180;

/// <summary>战斗结束时受到15点伤害，回合开始时额外获得一点能量</summary>
public sealed partial class RzdiyHex101Rune : RzdiyHexBatchRune
{
	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DynamicVar("CombatEndDamage", 15m),
		new EnergyVar(1)
	];

	protected override bool IsRoleAllowed(Player player) => true;

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return player == Owner ? amount + DynamicVars.Energy.BaseValue : amount;
	}

	// 必须在 Player.AfterCombatEnd() 清空格挡之前结算（AfterCombatVictory 已经晚了）：
	// EndCombatInternal → Hook.AfterCombatEnd → room.OnCombatEnded → player.AfterCombatEnd()（LoseBlockInternal 清零）
	// → Hook.AfterCombatVictory。所以这里用 AfterCombatEnd，且只带 Unpowered（不写 Unblockable）→ 15 点伤害可被格挡。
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
