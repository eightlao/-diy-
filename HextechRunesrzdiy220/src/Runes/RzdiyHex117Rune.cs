using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;

namespace HextechRunesrzdiy220;

/// <summary>「诅咒项链」（通用）：能量上限增加 1 点；你在地图上看不到房间类型（火堆诅咒开启时只保留休息处/火堆可见）。</summary>
public sealed class RzdiyHex117Rune : PackHexRune
{
	private const string UnknownRoomIcon = "map_unknown";

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new EnergyVar(1)
	];

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return player == Owner ? amount + DynamicVars.Energy.BaseValue : amount;
	}

	public override Task AfterObtained()
	{
		// 火堆诅咒开启时：选择我方诅咒项链后，清掉本机玩家在地图上画的字迹。
		FireCurseMap.ClearLocalDrawingsIfEnabled("player-hex-117-selected");
		// 控制台/其它模组在打开地图时补发：已创建的地图节点不会自动重跑 UpdateIcon，主动刷新一次。
		FireCurseMap.RefreshLocalMapPointVisuals("player-hex-117-selected");
		return Task.CompletedTask;
	}

	public override Task AfterRemoved()
	{
		// 控制台/替换移除时，把已绘制的地图图标恢复为正常房间类型。
		FireCurseMap.RefreshLocalMapPointVisuals("player-hex-117-removed");
		return Task.CompletedTask;
	}

	/// <summary>把普通地图节点的图标都换成未知房间。只影响本机画面，因此按本机玩家判断。</summary>
	[HarmonyPatch(typeof(NNormalMapPoint), "UpdateIcon")]
	[PackPatch("rune.rzdiy-117.room-type-icon", "诅咒项链：隐藏房间类型", Hexes = [typeof(RzdiyHex117Rune)], Optional = true)]
	private static class RoomTypeIconPatch
	{
		[HarmonyPostfix]
		private static void Postfix(NNormalMapPoint __instance)
		{
			if (RunManager.Instance.DebugOnlyGetState() is not { } runState
				|| LocalContext.GetMe(runState.Players)?.GetRelic<RzdiyHex117Rune>() == null)
			{
				return;
			}

			// 火堆诅咒开启时休息处保持原图标（可以被看清）；其余房间类型仍显示为未知。
			if (!FireCurseRules.ShouldHideNormalMapPointByPlayerCurse(__instance.Point.PointType, FireCurseSettings.Enabled))
			{
				return;
			}

			if (VanillaMembers.MapPointIcon?.GetValue(__instance) is TextureRect icon)
			{
				icon.Texture = ResourceLoader.Load<Texture2D>(NNormalMapPoint.IconPath(UnknownRoomIcon));
			}

			if (VanillaMembers.MapPointOutline?.GetValue(__instance) is TextureRect outline)
			{
				outline.Texture = ResourceLoader.Load<Texture2D>(NNormalMapPoint.OutlinePath(UnknownRoomIcon));
			}
		}
	}
}
