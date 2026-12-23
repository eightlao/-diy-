namespace HextechRunesrzdiy180;

/// <summary>每经过一层，获得等同于当前金币12%的金币</summary>
public sealed partial class RzdiyHex077Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task AfterRoomEntered(AbstractRoom room)
	{
		if (Owner.Creature.IsDead || Owner.Gold <= 0)
		{
			return;
		}

		int gain = FloorToInt(Owner.Gold * 0.12m);
		if (gain <= 0)
		{
			return;
		}

		Flash();
		await PlayerCmd.GainGold(gain, Owner);
	}
}
