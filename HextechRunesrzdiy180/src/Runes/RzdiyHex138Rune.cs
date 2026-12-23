namespace HextechRunesrzdiy180;

/// <summary>战斗开始时给予自己99层易伤，你获得100%伤害加成</summary>
public sealed partial class RzdiyHex138Rune : RzdiyHexBatchRune
{
	private const decimal SelfVulnerableAmount = 99m;
	private const decimal DamageBonusMultiplier = 2m;

	protected override bool IsRoleAllowed(Player player) => IsIroncladPlayer(player);

	public override async Task BeforeCombatStart()
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		Flash();
		VulnerablePower? vulnerable = await PowerCmd.Apply<VulnerablePower>(Owner.Creature, SelfVulnerableAmount, Owner.Creature, null);
		if (vulnerable != null)
		{
			vulnerable.SkipNextDurationTick = false;
		}
	}

	public override decimal ModifyDamageMultiplicativeCompat(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		if (amount <= 0m || !IsDamageFromOwnerToEnemyOrPreview(target, dealer, cardSource))
		{
			return 1m;
		}

		return DamageBonusMultiplier;
	}
}
