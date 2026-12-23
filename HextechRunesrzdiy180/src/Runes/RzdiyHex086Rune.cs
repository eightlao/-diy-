namespace HextechRunesrzdiy180;

/// <summary>「石化骨骼」（亡灵契约师）：回合开始时，获得 2 层覆甲并失去 1 点力量。</summary>
public sealed class RzdiyHex086Rune : PackHexRune
{
	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner || Owner.Creature.IsDead)
		{
			return;
		}

		Flash();
		await PowerCmd.Apply<PlatingPower>(choiceContext, Owner.Creature, 2m, Owner.Creature, null);
		await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, -1m, Owner.Creature, null);
	}
}
