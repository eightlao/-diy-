namespace HextechRunesrzdiy180;

/// <summary>战斗开始时，牌组里每有一张诅咒，获得2点力量</summary>
public sealed partial class RzdiyHex020Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task BeforeCombatStart()
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		int curseCount = Owner.Deck.Cards.Count(static card => card.Type == CardType.Curse);
		if (curseCount <= 0)
		{
			return;
		}

		Flash();
		await PowerCmd.Apply<StrengthPower>(Owner.Creature, curseCount * 2m, Owner.Creature, null);
	}
}
