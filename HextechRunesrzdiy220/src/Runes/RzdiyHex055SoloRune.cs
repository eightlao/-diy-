namespace HextechRunesrzdiy220;

/// <summary>「你强化不过我」（通用，仅单人）：你的回合开始时，你获得 2 点敏捷，所有敌人获得 1 点力量。</summary>
public sealed class RzdiyHex055SoloRune : PackHexRune
{
	private const decimal PlayerDexterity = 2m;
	private const decimal EnemyStrength = 1m;

	protected override bool IsSelectable(Player player) => !IsNetworkMultiplayer();

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (IsNetworkMultiplayer() || player != Owner || Owner.Creature.IsDead || Owner.Creature.CombatState is not { } combatState)
		{
			return;
		}

		Flash();
		await PowerCmd.Apply<DexterityPower>(choiceContext, Owner.Creature, PlayerDexterity, Owner.Creature, null);

		foreach (Creature enemy in combatState.Enemies.Where(static enemy => enemy.IsAlive).ToList())
		{
			await PowerCmd.Apply<StrengthPower>(choiceContext, enemy, EnemyStrength, Owner.Creature, null);
		}
	}
}
