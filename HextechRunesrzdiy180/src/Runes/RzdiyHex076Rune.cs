namespace HextechRunesrzdiy180;

/// <summary>每进入新的房间时，若你的金币小于400，则将你的金币补充至400</summary>
public sealed partial class RzdiyHex076Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	private const int GoldFloor = 400;

	public override async Task AfterRoomEntered(AbstractRoom room)
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		int missing = GoldFloor - Owner.Gold;
		if (missing <= 0)
		{
			return;
		}

		Flash();
		await PlayerCmd.GainGold(missing, Owner);
	}
}
