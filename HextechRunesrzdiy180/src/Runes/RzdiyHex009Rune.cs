using MegaCrit.Sts2.Core.Saves;

namespace HextechRunesrzdiy180;

/// <summary>获得两个手摇鼓（塔一观者遗物，参考并搜索对应遗物图与神格效果与外形图，一比一复刻，括号内容不显示）</summary>
public sealed partial class RzdiyHex009Rune : RzdiyHexBatchRune
{

	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Flash();
		for (int i = 0; i < 2; i++)
		{
			RelicModel damaru = ModelDb.Relic<RzdiyDamaruRelic>().ToMutable();
			SaveManager.Instance.MarkRelicAsSeen(damaru);
			await RelicCmd.Obtain(damaru, Owner);
		}
	}
}
