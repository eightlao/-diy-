namespace HextechRunesrzdiy180;

/// <summary>「暗淡多面体」（通用）：每回合额外获得 1 点能量；每场战斗第一回合少抽 3 张牌。</summary>
public sealed class RzdiyHex100Rune : PackHexRune
{
	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new CardsVar(3),
		new EnergyVar(1)
	];

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return player == Owner ? amount + DynamicVars.Energy.BaseValue : amount;
	}

	public override decimal ModifyHandDraw(Player player, decimal count)
	{
		return player == Owner && IsOwnersFirstTurn
			? Math.Max(0m, count - DynamicVars.Cards.BaseValue)
			: count;
	}
}
