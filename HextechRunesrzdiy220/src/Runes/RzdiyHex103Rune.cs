namespace HextechRunesrzdiy220;

/// <summary>「虚冕」（储君）：每回合额外获得 1 点能量；手牌里有能打出的更高稀有度的牌时，必须先打出那张牌。</summary>
public sealed class RzdiyHex103Rune : PackHexRune
{
	// 判断其他手牌能不能打出时，原版会再次询问 ShouldPlay；这时只看其他限制，不再比较稀有度。同步进出，不会留到查询之后。
	private bool _checkingOtherCards;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new EnergyVar(1)
	];

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return player == Owner ? amount + DynamicVars.Energy.BaseValue : amount;
	}

	public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType)
	{
		// 只限制玩家手动出牌，自动打出不受影响。
		if (_checkingOtherCards
			|| autoPlayType != AutoPlayType.None
			|| card.Owner != Owner
			|| Owner.Creature.IsDead
			|| card.Pile is not { Type: PileType.Hand } hand)
		{
			return true;
		}

		_checkingOtherCards = true;
		try
		{
			return !hand.Cards.Any(other => other.Rarity > card.Rarity && other.CanPlay());
		}
		finally
		{
			_checkingOtherCards = false;
		}
	}
}
