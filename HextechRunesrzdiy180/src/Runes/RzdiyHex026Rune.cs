using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models.Potions;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Potions;

namespace HextechRunesrzdiy180;

/// <summary>「异蛇精华」（通用）：药水栏位加 2；战斗开始时获得 2 瓶异蛇之油；异蛇之油不能丢弃。</summary>
public sealed class RzdiyHex026Rune : PackHexRune
{
	private const int ExtraPotionSlots = 2;
	private const int SneckoOilsPerCombat = 2;

	public override bool HasUponPickupEffect => true;

	public override Task AfterObtained()
	{
		Flash();
		Owner.AddToMaxPotionCount(ExtraPotionSlots);
		return Task.CompletedTask;
	}

	public override async Task BeforeCombatStart()
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		for (int i = 0; i < SneckoOilsPerCombat; i++)
		{
			if (!(await PotionCmd.TryToProcure<SneckoOil>(Owner)).success)
			{
				return;
			}
		}
	}

	private static bool IsUndiscardable(PotionModel? potion)
	{
		return potion is SneckoOil && potion.Owner.GetRelic<RzdiyHex026Rune>() != null;
	}

	/// <summary>点丢弃按钮时只关掉弹窗。</summary>
	/// <remarks>原版没有“能否丢弃”的 Hook，而且按下后会先把栏位置灰，等药水真的丢掉才恢复，因此只能在这之前跳过。</remarks>
	[HarmonyPatch(typeof(NPotionPopup), "OnDiscardButtonPressed")]
	[PackPatch("rune.rzdiy-026.discard-button", "异蛇精华", Hexes = [typeof(RzdiyHex026Rune)])]
	private static class DiscardButtonPatch
	{
		[HarmonyPrefix]
		[HarmonyPriority(Priority.Low)]
		private static bool Prefix(NPotionPopup __instance)
		{
			if (VanillaMembers.PotionPopupHolder?.GetValue(__instance) is not NPotionHolder holder || !IsUndiscardable(holder.Potion?.Model))
			{
				return true;
			}

			__instance.Remove();
			return false;
		}
	}

	/// <summary>事件等不经过丢弃按钮的丢弃同样无效。</summary>
	/// <remarks>原版没有“能否丢弃”的 Hook，因此只在目标是异蛇之油时跳过，并照原版取消丢弃的做法恢复药水和栏位的状态。</remarks>
	[HarmonyPatch(typeof(PotionCmd), nameof(PotionCmd.Discard), typeof(PotionModel))]
	[PackPatch("rune.rzdiy-026.discard-command", "异蛇精华", Hexes = [typeof(RzdiyHex026Rune)])]
	private static class DiscardCommandPatch
	{
		[HarmonyPrefix]
		[HarmonyPriority(Priority.Low)]
		private static bool Prefix(PotionModel potion, ref Task __result)
		{
			if (!IsUndiscardable(potion))
			{
				return true;
			}

			potion.AfterUsageCanceled();
			if (LocalContext.IsMe(potion.Owner))
			{
				NRun.Instance?.GlobalUi.TopBar.PotionContainer.OnPotionUseOrDiscardCanceled(potion);
			}

			__result = Task.CompletedTask;
			return false;
		}
	}
}
