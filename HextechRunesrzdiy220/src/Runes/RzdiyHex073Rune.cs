using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunesrzdiy220;

/// <summary>「飞翔之火」（通用）：位于休息处时，下一步可以去下一行的任意节点。</summary>
/// <remarks>走与羽翼之靴相同的原版 ShouldAllowFreeTravel 整行放行；休息处预览时与前方节点一样只读，休息结束后才可点。</remarks>
public sealed class RzdiyHex073Rune : PackHexRune
{
	// 只对本地持有者放行：联机时每个客户端各算自己能投票的节点，最后由原版在所有票里随机选一条。
	public override bool ShouldAllowFreeTravel()
	{
		return LocalContext.IsMe(Owner) && Owner.RunState.CurrentMapPoint?.PointType == MapPointType.RestSite;
	}

	/// <summary>
	/// 多人局的「羽翼之靴」（原版只允许单人出现）：仿照「飞翔之火」的多人效果——
	/// 只有本机持有者、且当前位于休息处时，才能无视路线选下一行任意节点；
	/// 原版 ShouldAllowFreeTravel 在所有客户端都无条件放行，会绕开“各客户端本地可选点→各投一票”的原版走法。
	/// 单人局保持原版行为（任何楼层、3 次机会）不变。
	/// </summary>
	[HarmonyPatch(typeof(WingedBoots), nameof(WingedBoots.ShouldAllowFreeTravel))]
	[PackPatch("rune.rzdiy-073.winged-boots-multiplayer", "飞翔之火 / 羽翼之靴（多人）", Hexes = [typeof(RzdiyHex073Rune)])]
	private static class WingedBootsMultiplayerPatch
	{
		[HarmonyPostfix]
		private static void Postfix(WingedBoots __instance, ref bool __result)
		{
			if (!__result || __instance.Owner is not { } owner || owner.RunState is not RunState runState || runState.Players.Count <= 1)
			{
				return;
			}

			__result = LocalContext.IsMe(owner) && runState.CurrentMapPoint?.PointType == MapPointType.RestSite;
		}
	}
}
