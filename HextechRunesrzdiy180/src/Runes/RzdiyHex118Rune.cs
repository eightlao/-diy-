using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace HextechRunesrzdiy180;

/// <summary>在每回合开始时获得能量，你无法看清敌人意图</summary>
public sealed partial class RzdiyHex118Rune : RzdiyHexBatchRune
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

	// 意图隐藏没有模型级开关：复用原版 NIntent 的显示节点，持有符文时把意图容器透明度归零并屏蔽悬停。
	// 按本地玩家（LocalContext.GetMe）判定是否隐藏本机意图 UI；表现层改动不影响意图逻辑。
	[HarmonyPatch(typeof(NIntent), "UpdateVisuals")]
	[PackPatch("rune.rdiy-118.intent-icon", "符文圆顶：无法看清敌人意图", Hexes = [typeof(RzdiyHex118Rune)])]
	private static class IntentVisibilityPatch
	{
		[HarmonyPostfix]
		private static void Postfix(NIntent __instance)
		{
			try
			{
				if (!IsRuneActive())
				{
					return;
				}

				Control? holder = IntentHolderField?.GetValue(__instance) as Control;
				if (holder != null)
				{
					holder.Modulate = Colors.Transparent;
				}
			}
			catch (Exception ex)
			{
				PackLog.Warn("Rzdiy118", $"Intent hiding failed: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}

	[HarmonyPatch(typeof(NIntent), "OnHovered")]
	[PackPatch("rune.rdiy-118.intent-hover", "符文圆顶：无法看清敌人意图", Hexes = [typeof(RzdiyHex118Rune)])]
	private static class IntentHoverPatch
	{
		[HarmonyPrefix]
		private static bool Prefix()
		{
			return !IsRuneActive();
		}
	}

	private static readonly FieldInfo? IntentHolderField = typeof(NIntent).GetField("_intentHolder", BindingFlags.Instance | BindingFlags.NonPublic);
	[ThreadStatic] private static ulong _lastIntentFrame;
	[ThreadStatic] private static bool _lastIntentActive;

	// NIntent.UpdateVisuals 会对每个敌人意图高频触发；同一帧只做一次本地玩家遗物查询。
	private static bool IsRuneActive()
	{
		ulong frame = Engine.GetProcessFrames();
		if (frame == _lastIntentFrame) return _lastIntentActive;
		RunState? runState = RunManager.Instance.DebugOnlyGetState();
		_lastIntentActive = runState != null && LocalContext.GetMe(runState.Players)?.GetRelic<RzdiyHex118Rune>() != null;
		_lastIntentFrame = frame;
		return _lastIntentActive;
	}
}
