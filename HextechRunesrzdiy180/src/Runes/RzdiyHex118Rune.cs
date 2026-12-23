using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace HextechRunesrzdiy180;

/// <summary>「符文圆顶」（通用）：能量上限增加 1 点；你看不到敌人的意图。</summary>
public sealed class RzdiyHex118Rune : PackHexRune
{
	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new EnergyVar(1)
	];

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return player == Owner ? amount + DynamicVars.Energy.BaseValue : amount;
	}

	// 只影响本机画面，因此按本机玩家判断。
	private static bool IsHiddenForLocalPlayer()
	{
		return RunManager.Instance.DebugOnlyGetState() is { } runState
			&& LocalContext.GetMe(runState.Players)?.GetRelic<RzdiyHex118Rune>() != null;
	}

	[HarmonyPatch(typeof(NIntent), "UpdateVisuals")]
	[PackPatch("rune.rzdiy-118.intent-icon", "符文圆顶：隐藏敌人意图", Hexes = [typeof(RzdiyHex118Rune)], Optional = true)]
	private static class IntentIconPatch
	{
		[HarmonyPostfix]
		private static void Postfix(NIntent __instance)
		{
			if (IsHiddenForLocalPlayer() && VanillaMembers.IntentHolder?.GetValue(__instance) is Control holder)
			{
				holder.Modulate = Colors.Transparent;
			}
		}
	}

	/// <summary>意图隐藏后，鼠标悬停也不再弹出意图说明。</summary>
	/// <remarks>只能跳过原方法：它唯一做的事就是弹出说明，没有可以改写的返回值或 Hook。</remarks>
	[HarmonyPatch(typeof(NIntent), "OnHovered")]
	[PackPatch("rune.rzdiy-118.intent-hover", "符文圆顶：隐藏意图说明", Hexes = [typeof(RzdiyHex118Rune)], Optional = true)]
	private static class IntentHoverPatch
	{
		[HarmonyPrefix]
		[HarmonyPriority(Priority.Low)]
		private static bool Prefix()
		{
			return !IsHiddenForLocalPlayer();
		}
	}
}
