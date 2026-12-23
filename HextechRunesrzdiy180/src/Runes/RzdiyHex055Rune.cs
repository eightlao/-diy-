namespace HextechRunesrzdiy180;

/// <summary>「你强化不过我」（通用，联机）：自己的回合开始时，所有玩家获得 2 点敏捷，所有敌人获得 1 点力量。</summary>
public sealed class RzdiyHex055Rune : PackHexRune, IMultiplayerOnlyHex
{
	private const decimal PlayerDexterity = 2m;
	private const decimal EnemyStrength = 1m;

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner || Owner.Creature.IsDead || Owner.Creature.CombatState is not { } combatState)
		{
			return;
		}

		Flash();
		foreach (Player target in combatState.Players.Where(static target => target.Creature.IsAlive).OrderBy(static target => target.NetId).ToList())
		{
			await PowerCmd.Apply<DexterityPower>(choiceContext, target.Creature, PlayerDexterity, Owner.Creature, null);
		}

		foreach (Creature enemy in combatState.Enemies.Where(static enemy => enemy.IsAlive).ToList())
		{
			await PowerCmd.Apply<StrengthPower>(choiceContext, enemy, EnemyStrength, Owner.Creature, null);
		}
	}
}
