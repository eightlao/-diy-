namespace HextechRunesrzdiy220;

/// <summary>「分裂金币」（通用）：每经过一层，获得当前金币 12% 的金币。</summary>
public sealed class RzdiyHex077Rune : PackHexRune
{
	private const decimal GoldRatio = 0.12m;

	public override async Task AfterRoomEntered(AbstractRoom room)
	{
		// 事件里触发的战斗是嵌在事件房间里的第二个房间，层数没有变。
		if (Owner.RunState.BaseRoom != room || Owner.Creature.IsDead)
		{
			return;
		}

		int gain = FloorToInt(Owner.Gold * GoldRatio);
		if (gain > 0)
		{
			Flash();
			await PlayerCmd.GainGold(gain, Owner);
		}
	}
}
