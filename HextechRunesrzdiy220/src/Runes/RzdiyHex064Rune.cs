namespace HextechRunesrzdiy220;

/// <summary>「奇异果」（通用）：拾起时获得 30 点最大生命值；在休息处休息时改为回复已损失生命值的 15%。</summary>
public sealed class RzdiyHex064Rune : PackHexRune
{
	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Flash();
		await CreatureCmd.GainMaxHp(Owner.Creature, 30m);
	}

	public override decimal ModifyRestSiteHealAmount(Creature creature, decimal amount)
	{
		return creature == Owner.Creature
			? Math.Floor(Math.Max(0m, creature.MaxHp - creature.CurrentHp) * 0.15m)
			: amount;
	}
}
