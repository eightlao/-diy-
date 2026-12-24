namespace HextechRunesrzdiy180;

/// <summary>「当头棒喝」（通用）：战斗开始时，所有敌人失去 30 点生命，无视格挡，不受力量、易伤等影响。</summary>
public sealed class RzdiyHex070Rune : PackHexRune
{
	public override async Task BeforeCombatStart()
	{
		if (Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding || Owner.Creature.CombatState is not { } combatState)
		{
			return;
		}

		List<Creature> enemies = combatState.Enemies.Where(static enemy => enemy.IsAlive).ToList();
		if (enemies.Count == 0)
		{
			return;
		}

		Flash();
		await HextechGameApiCompat.Damage(
			new BlockingPlayerChoiceContext(),
			enemies,
			30m,
			ValueProp.Unblockable | ValueProp.Unpowered,
			dealer: null,
			cardSource: null);
	}
}
