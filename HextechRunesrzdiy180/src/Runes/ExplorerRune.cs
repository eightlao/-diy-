using MegaCrit.Sts2.Core.Map;

namespace HextechRunesrzdiy180;

/// <summary>探索者（通用，白银）：本层地图额外 2 个 Unknown 节点。</summary>
public sealed class ExplorerRune : HextechRelicBase
{
	public override ActMap ModifyGeneratedMap(IRunState runState, ActMap map, int actIndex)
	{
		return HextechMapAugmentation.Apply(runState, map, actIndex);
	}
}
