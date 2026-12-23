namespace HextechRunesrzdiy180;

/// <summary>「巫毒娃娃+」（通用）：战斗开始时，牌组里每有一张诅咒牌，获得 2 点力量。</summary>
public sealed class RzdiyHex020Rune : PackHexRune
{
	private const int StrengthPerCurse = 2;

	public override async Task BeforeCombatStart()
	{
		int strength = StrengthPerCurse * Owner.Deck.Cards.Count(static card => card.Type == CardType.Curse);
		if (Owner.Creature.IsDead || strength == 0)
		{
			return;
		}

		Flash();
		await PowerCmd.Apply<StrengthPower>(Owner.Creature, strength, Owner.Creature, null);
	}
}
