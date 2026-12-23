namespace HextechRunesrzdiy180;

/// <summary>获得集中时多获得一点，失去集中时少失去一点</summary>
public sealed partial class RzdiyHex050Rune : RzdiyHexBatchRune
{

	protected override bool IsRoleAllowed(Player player) => IsDefectPlayer(player);

	// 集中都经 PowerCmd.Apply / ModifyAmount 施加，正负偏移都会走 TryModifyPowerAmountReceived：
	// 金额 +1 让“获得”多 1 点；对负偏移同样 +1，则绝对值的“失去”少 1 点。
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
