namespace HextechRunesrzdiy220;

/// <summary>「一对手摇鼓」（通用）：拾起时获得 2 个手摇鼓。</summary>
public sealed class RzdiyHex009Rune : PackHexRune
{
	private const int DamaruCount = 2;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Flash();
		for (int i = 0; i < DamaruCount; i++)
		{
			await RelicCmd.Obtain<RzdiyDamaruRelic>(Owner);
		}
	}
}
