using MegaCrit.Sts2.Core.Map;

namespace HextechRunesrzdiy220;

/// <summary>「探索者」（通用，白银）：每幕地图在首领前多两个未知节点。</summary>
public sealed class ExplorerRune : PackHexRune
{
	public override ActMap ModifyGeneratedMap(IRunState runState, ActMap map, int actIndex)
	{
		return MapAugmentation.Apply(runState, map);
	}
}
