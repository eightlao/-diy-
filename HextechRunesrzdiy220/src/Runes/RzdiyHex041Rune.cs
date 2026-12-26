namespace HextechRunesrzdiy220;

/// <summary>「弱击」（猎人）：给予敌人的虚弱层数翻倍。</summary>
public sealed class RzdiyHex041Rune : PackHexRune
{
	public override decimal ModifyPowerAmountGivenMultiplicative(
		PowerModel power,
		Creature giver,
		decimal amount,
		Creature? target,
		CardModel? cardSource)
	{
		return power is WeakPower
			&& giver == Owner.Creature
			&& amount > 0m
			&& target != null
			&& target.Side != Owner.Creature.Side
				? 2m
				: 1m;
	}
}
