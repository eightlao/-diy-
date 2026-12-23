using MegaCrit.Sts2.Core.Models.Potions;
using MegaCrit.Sts2.Core.Nodes.Potions;

namespace HextechRunesrzdiy180;

/// <summary>你的药剂持有上限+2，进入战斗时额外获得两瓶异蛇之油，你的异蛇之油无法丢弃</summary>
public sealed partial class RzdiyHex026Rune : RzdiyHexBatchRune
{
	private const int ExtraPotionSlotCount = 2;
	private const int SneckoOilsPerCombat = 2;

	public override bool HasUponPickupEffect => true;


	protected override bool IsRoleAllowed(Player player) => true;

	public override Task AfterObtained()
	{
		Flash();
		Owner.AddToMaxPotionCount(ExtraPotionSlotCount);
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
			PotionProcureResult result = await PotionCmd.TryToProcure<SneckoOil>(Owner);
			if (!result.success)
			{
				break;
			}
		}
	}

	// “你的异蛇之油无法丢弃”：原版丢弃药剂统一走 PotionCmd.Discard（药水栏丢弃按钮/丢弃动作都经它）。
	// 注意：DiscardPotionGameAction 的 OnDiscardButtonPressed 会先 _holder.DisableUntilPotionRemoved()（关弹窗并把槽置灰），
	// 然后等 PotionDiscarded 事件来清槽。若只让 PotionCmd.Discard 空返回，事件永远不来，该药水槽永久灰掉=“卡死”。
	// 因此 UI 层（NPotionPopup.OnDiscardButtonPressed）直接拦截：关弹窗、不入队，槽保持可用。
	[HarmonyPatch(typeof(NPotionPopup), "OnDiscardButtonPressed")]
	private static class SneckoOilDiscardButtonPatch
	{
		private static readonly FieldInfo PopupHolderField = typeof(NPotionPopup).GetField("_holder", BindingFlags.Instance | BindingFlags.NonPublic);

		[HarmonyPrefix]
		private static bool Prefix(NPotionPopup __instance)
		{
			try
			{
				if (PopupHolderField?.GetValue(__instance) is NPotionHolder { Potion: { Model: SneckoOil potion } }
					&& potion.Owner.GetRelic<RzdiyHex026Rune>() != null)
				{
					__instance.Remove();
					return false;
				}
			}
			catch (Exception ex)
			{
				PackLog.Warn("Rzdiy026", $"SneckoOil discard popup block failed: {ex.GetType().Name}: {ex.Message}");
			}

			return true;
		}
	}

	// 其它调用方仍可能直接走 PotionCmd.Discard（脚本/事件）：拦截并复刻 DiscardPotionGameAction.CancelAction 的 UI 取消清理，
	// 避免出现“药水还在但槽位被置灰”的半取消状态。
	[HarmonyPatch(typeof(PotionCmd), nameof(PotionCmd.Discard))]
	private static class SneckoOilCannotBeDiscardedPatch
	{
		[HarmonyPrefix]
		private static bool Prefix(PotionModel potion, ref Task __result)
		{
			try
			{
				if (potion is SneckoOil && potion.Owner.GetRelic<RzdiyHex026Rune>() != null)
				{
					try
					{
						if (MegaCrit.Sts2.Core.Context.LocalContext.IsMe(potion.Owner)
							&& MegaCrit.Sts2.Core.Nodes.NRun.Instance?.GlobalUi?.TopBar?.PotionContainer is { } container)
						{
							container.OnPotionUseOrDiscardCanceled(potion);
						}
						potion.AfterUsageCanceled();
					}
					catch (Exception ex)
					{
						PackLog.Warn("Rzdiy026", $"SneckoOil discard cancel cleanup failed: {ex.GetType().Name}: {ex.Message}");
					}

					__result = Task.CompletedTask;
					return false;
				}
			}
			catch (Exception)
			{
			}

			return true;
		}
	}
}
