using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Map;

namespace HextechRunesrzdiy180;

/// <summary>「飞翔之火」（通用）：位于休息处时，下一步可以去下一行的任意节点。</summary>
public sealed class RzdiyHex073Rune : PackHexRune
{
	// 只对本地持有者放行：联机时每个客户端各算自己能投票的节点，最后由原版在所有票里随机选一条。
	public override bool ShouldAllowFreeTravel()
	{
		return LocalContext.IsMe(Owner) && Owner.RunState.CurrentMapPoint?.PointType == MapPointType.RestSite;
	}
}
