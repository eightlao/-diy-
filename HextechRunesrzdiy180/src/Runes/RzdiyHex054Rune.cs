using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Saves;

namespace HextechRunesrzdiy180;

/// <summary>随机获得三个普通遗物</summary>
public sealed partial class RzdiyHex054Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Flash();
		for (int i = 0; i < 3; i++)
		{
			RelicModel relic = RelicFactory.PullNextRelicFromFront(Owner, RelicRarity.Common).ToMutable();
			SaveManager.Instance.MarkRelicAsSeen(relic);
			await RelicCmd.Obtain(relic, Owner);
		}
	}
}
