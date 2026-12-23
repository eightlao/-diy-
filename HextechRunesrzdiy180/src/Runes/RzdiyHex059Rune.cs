namespace HextechRunesrzdiy180;

/// <summary>「碎渣工艺」（故障机器人）：场上只剩一个敌人时，玻璃充能球造成的伤害翻倍。</summary>
public sealed class RzdiyHex059Rune : PackHexRune
{
	public override decimal ModifyOrbValue(OrbModel orb, decimal value)
	{
		return value > 0m
			&& orb is GlassOrb { IsMutable: true }
			&& orb.Owner == Owner
			&& Owner.Creature.CombatState?.Enemies.Count(static enemy => enemy.IsAlive) == 1
				? value * 2m
				: value;
	}
}
