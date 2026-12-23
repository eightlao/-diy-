using Godot;

namespace HextechRunesrzdiy180;

/// <summary>若场上只有一个敌人时，玻璃球造成的伤害翻倍</summary>
public sealed partial class RzdiyHex059Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => IsDefectPlayer(player);

	// 玻璃球 PassiveVal/EvokeVal 都会经过 ModifyOrbValue；仅存活敌人数恰为 1 时翻倍。
	public override decimal ModifyOrbValue(OrbModel orb, decimal value)
	{
		if (value <= 0m || orb.IsCanonical || orb is not GlassOrb || orb.Owner != Owner)
		{
			return value;
		}

		HextechCombatState? combatState = Owner.Creature.CombatState;
		if (combatState == null)
		{
			return value;
		}

		int aliveEnemies = combatState.Enemies.Count(static e => !e.IsDead);
		return aliveEnemies == 1 ? value * 2m : value;
	}
}
