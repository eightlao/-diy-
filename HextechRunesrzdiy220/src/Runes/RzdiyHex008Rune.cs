namespace HextechRunesrzdiy220;

/// <summary>「隐秘之袍」（通用）：战斗开始时，每有 20 点已损失的生命值，获得 1 点敏捷。</summary>
public sealed class RzdiyHex008Rune : PackHexRune
{
	private const int LostHpPerDexterity = 20;

	public override async Task BeforeCombatStart()
	{
		int dexterity = (Owner.Creature.MaxHp - Owner.Creature.CurrentHp) / LostHpPerDexterity;
		if (Owner.Creature.IsDead || dexterity <= 0)
		{
			return;
		}

		Flash();
		await PowerCmd.Apply<DexterityPower>(Owner.Creature, dexterity, Owner.Creature, null);
	}
}
