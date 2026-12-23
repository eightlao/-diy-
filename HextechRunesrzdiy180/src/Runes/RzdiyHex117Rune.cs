using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;

namespace HextechRunesrzdiy180;

/// <summary>在每回合开始时获得能量，你无法看清房间类型</summary>
public sealed partial class RzdiyHex117Rune : RzdiyHexBatchRune
{
	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new EnergyVar(1)
	];

	protected override bool IsRoleAllowed(Player player) => true;

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return player == Owner ? amount + DynamicVars.Energy.BaseValue : amount;
	}

	// 房间类型只体现在地图节点的贴图（NNormalMapPoint.UpdateIcon）上，没有模型钩子可改。
	// 带条件守卫的针对性 Postfix：仅在持有该符文时把所有普通地图节点图标替换为 Unknown 图标。
	[HarmonyPatch(typeof(NNormalMapPoint), "UpdateIcon")]
	[PackPatch("rune.rdiy-117.room-type-icon", "诅咒项链：无法看清房间类型", Hexes = [typeof(RzdiyHex117Rune)])]
	private static class RoomTypeIconPatch
	{
		[HarmonyPostfix]
		private static void Postfix(NNormalMapPoint __instance)
		{
			try
			{
				if (!IsRuneActive())
				{
					return;
				}

				TextureRect? icon = IconField?.GetValue(__instance) as TextureRect;
				TextureRect? outline = OutlineField?.GetValue(__instance) as TextureRect;
				if (icon != null)
				{
					icon.Texture = ResourceLoader.Load<Texture2D>(NNormalMapPoint.IconPath("map_unknown"), null, ResourceLoader.CacheMode.Reuse);
				}

				if (outline != null)
				{
					outline.Texture = ResourceLoader.Load<Texture2D>(NNormalMapPoint.OutlinePath("map_unknown"), null, ResourceLoader.CacheMode.Reuse);
				}
			}
			catch (Exception ex)
			{
				PackLog.Warn("Rzdiy117", $"Room type icon hiding failed: {ex.GetType().Name}: {ex.Message}");
			}
		}

		private static readonly FieldInfo? IconField = typeof(NNormalMapPoint).GetField("_icon", BindingFlags.Instance | BindingFlags.NonPublic);
		private static readonly FieldInfo? OutlineField = typeof(NNormalMapPoint).GetField("_outline", BindingFlags.Instance | BindingFlags.NonPublic);
		[ThreadStatic] private static ulong _lastFrame;
		[ThreadStatic] private static bool _lastActive;

		// 地图界面一次刷新会对每个节点调用 UpdateIcon；同一帧只查一次本地玩家遗物。
		private static bool IsRuneActive()
		{
			ulong frame = Engine.GetProcessFrames();
			if (frame == _lastFrame) return _lastActive;
			RunState? runState = RunManager.Instance.DebugOnlyGetState();
			_lastActive = runState != null && LocalContext.GetMe(runState.Players)?.GetRelic<RzdiyHex117Rune>() != null;
			_lastFrame = frame;
			return _lastActive;
		}
	}
}
