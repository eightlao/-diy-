using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;

namespace HextechRunesrzdiy220;

/// <summary>「诅咒项链」（通用）：能量上限增加 1 点；你在地图上看不到房间类型。</summary>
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
