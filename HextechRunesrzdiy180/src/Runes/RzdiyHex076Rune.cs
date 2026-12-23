namespace HextechRunesrzdiy180;

/// <summary>「有形幸运」（通用）：进入新房间时，如果金币少于 400，补充到 400。</summary>
public sealed class RzdiyHex076Rune : PackHexRune
{
	private const int GoldFloor = 400;

	public override async Task AfterRoomEntered(AbstractRoom room)
	{
		int missing = GoldFloor - Owner.Gold;
		if (Owner.Creature.IsAlive && missing > 0)
		{
			Flash();
			await PlayerCmd.GainGold(missing, Owner);
		}
	}
}
