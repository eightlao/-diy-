namespace HextechRunesrzdiy180;

/// <summary>「符文立方体」（战士）：战斗中每当你失去生命值时，抽 1 张牌。</summary>
public sealed class RzdiyHex067Rune : PackHexRune
{
	public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
	{
		if (creature != Owner.Creature
			|| delta >= 0m
			|| creature.IsDead
			|| CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}

		Flash();
		await CardPileCmd.Draw(new BlockingPlayerChoiceContext(), 1m, Owner);
	}
}
