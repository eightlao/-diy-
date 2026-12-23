namespace HextechRunesrzdiy180;

/// <summary>战斗开始时，你每有20点已损失的生命值，获得一点敏捷</summary>
public sealed partial class RzdiyHex008Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task BeforeCombatStart()
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		int lostHp = Owner.Creature.MaxHp - Owner.Creature.CurrentHp;
		int dexterity = lostHp / 20;
		if (dexterity <= 0)
		{
			return;
		}

		Flash();
		await PowerCmd.Apply<DexterityPower>(Owner.Creature, dexterity, Owner.Creature, null);
	}
}
