namespace HextechRunesrzdiy180;

/// <summary>获得30点生命上限，现在你在火堆休息时，只能恢复已损生命值的15%</summary>
public sealed partial class RzdiyHex064Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Flash();
		await CreatureCmd.GainMaxHp(Owner.Creature, 30m);
	}

	public override decimal ModifyRestSiteHealAmount(Creature creature, decimal amount)
	{
		if (creature != Owner.Creature)
		{
			return amount;
		}

		decimal missingHp = Math.Max(0m, creature.MaxHp - creature.CurrentHp);
		return Math.Floor(missingHp * 0.15m);
	}
}
