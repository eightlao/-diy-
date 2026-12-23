namespace HextechRunesrzdiy180;

/// <summary>获得等同于当前金币数100%的金币</summary>
public sealed partial class RzdiyHex078Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		if (Owner.Creature.IsDead || Owner.Gold <= 0)
		{
			return;
		}

		int gain = Owner.Gold;
		Flash();
		await PlayerCmd.GainGold(gain, Owner);
	}
}
