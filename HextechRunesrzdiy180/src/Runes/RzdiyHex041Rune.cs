namespace HextechRunesrzdiy180;

/// <summary>你给予的虚弱翻倍</summary>
public sealed partial class RzdiyHex041Rune : RzdiyHexBatchRune
{

	protected override bool IsRoleAllowed(Player player) => IsSilentPlayer(player);

	public override decimal ModifyPowerAmountGivenMultiplicative(
		PowerModel power,
		Creature giver,
		decimal amount,
		Creature? target,
		CardModel? cardSource)
	{
		if (power is not WeakPower
			|| giver != Owner.Creature
			|| amount <= 0m
			|| target == null
			|| target.Side == Owner.Creature.Side)
		{
			return 1m;
		}

		return 2m;
	}
}
