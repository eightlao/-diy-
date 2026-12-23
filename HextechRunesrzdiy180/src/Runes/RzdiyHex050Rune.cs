namespace HextechRunesrzdiy180;

/// <summary>「全神贯注」（故障机器人）：获得集中时多获得 1 点，失去集中时少失去 1 点。</summary>
public sealed class RzdiyHex050Rune : PackHexRune
{
	// 失去集中时数值为负，同样加 1 就是少失去 1 点。
	public override bool TryModifyPowerAmountReceived(
		PowerModel canonicalPower,
		Creature target,
		decimal amount,
		Creature? applier,
		out decimal modifiedAmount)
	{
		modifiedAmount = amount;
		if (canonicalPower is not FocusPower || target != Owner.Creature || amount == 0m)
		{
			return false;
		}

		modifiedAmount = amount + 1m;
		return true;
	}
}
