using MegaCrit.Sts2.Core.Entities.Relics;

namespace HextechRunesrzdiy180;

/// <summary>「古地树实」（通用）：拾起时随机获得 3 个普通遗物。</summary>
public sealed class RzdiyHex054Rune : PackHexRune
{
	private const int RelicCount = 3;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Flash();
		for (int i = 0; i < RelicCount; i++)
		{
			await RelicCmd.Obtain(RelicFactory.PullNextRelicFromFront(Owner, RelicRarity.Common).ToMutable(), Owner);
		}
	}
}
