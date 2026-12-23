using MegaCrit.Sts2.Core.Map;

namespace HextechRunesrzdiy180;

/// <summary>位于火堆节点时，你下一步行动可以无视当前的路线</summary>
public sealed partial class RzdiyHex073Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	// 原版 MapTravel 在 ShouldAllowFreeTravel() 为 true 时放行下一整行的所有节点（不要求是当前节点的子节点）。
	public override bool ShouldAllowFreeTravel()
	{
		// 只对本地持有者放行：多人时各客户端各自计算可走点（非持有者仍受原版路径限制）；
		// 各人投票后由原版 MapSelectionSynchronizer 在票中随机选路线。
		return MegaCrit.Sts2.Core.Context.LocalContext.IsMe(Owner)
			&& Owner.RunState.CurrentMapPoint?.PointType == MapPointType.RestSite;
	}
}
