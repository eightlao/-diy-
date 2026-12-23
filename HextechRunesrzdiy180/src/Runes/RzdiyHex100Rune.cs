namespace HextechRunesrzdiy180;

/// <summary>第一回合开始时少抽三张，回合开始时额外获得一点能量</summary>
public sealed partial class RzdiyHex100Rune : RzdiyHexBatchRune
{
	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new CardsVar(3),
		new EnergyVar(1)
	];

	protected override bool IsRoleAllowed(Player player) => true;

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return player == Owner ? amount + DynamicVars.Energy.BaseValue : amount;
	}

	public override decimal ModifyHandDraw(Player player, decimal count)
	{
		if (player != Owner || !IsOwnersFirstTurn)
		{
			return count;
		}

		return Math.Max(0m, count - DynamicVars.Cards.BaseValue);
	}
}
