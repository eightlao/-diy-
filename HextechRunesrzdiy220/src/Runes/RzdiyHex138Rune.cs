namespace HextechRunesrzdiy220;

/// <summary>「恐暴」（战士）：战斗开始时获得 99 层易伤；你对敌人造成的伤害翻倍。</summary>
public sealed class RzdiyHex138Rune : PackHexRune
{
	private const decimal SelfVulnerableAmount = 99m;
	private const decimal DamageMultiplier = 2m;

	public override async Task BeforeCombatStart()
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		Flash();
		if (await PowerCmd.Apply<VulnerablePower>(Owner.Creature, SelfVulnerableAmount, Owner.Creature, null) is { } vulnerable)
		{
			// 从第一个回合起就减少层数。
			vulnerable.SkipNextDurationTick = false;
		}
	}

	public override decimal ModifyDamageMultiplicativeCompat(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		return amount > 0m && IsDamageFromOwnerToEnemyOrPreview(target, dealer, cardSource) ? DamageMultiplier : 1m;
	}
}
