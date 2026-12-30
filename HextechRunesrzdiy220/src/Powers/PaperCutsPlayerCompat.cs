using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace HextechRunesrzdiy220;

/// <summary>「纸伤难愈」（PaperCutsPower）玩家侧兼容规则（纯函数，便于离线回归）。</summary>
internal static class PaperCutsPlayerCompatRules
{
	/// <summary>
	/// 原版 PaperCutsPower 只处理「持有者造成未被格挡攻击伤害 → 玩家目标失去最大生命」，
	/// 玩家持有该能力时原逻辑不会命中（target.IsPlayer 为 false）。
	/// 玩家持有者的对称规则：对敌方造成未被格挡的攻击伤害时，该敌方失去等同于层数的最大生命。
	/// </summary>
	internal static bool ShouldReduceEnemyMaxHp(bool ownerIsPlayer, bool dealerIsOwner, bool targetIsEnemy, bool isPoweredAttack, int unblockedDamage)
	{
		return ownerIsPlayer && dealerIsOwner && targetIsEnemy && isPoweredAttack && unblockedDamage > 0;
	}
}

/// <summary>
/// 纸伤难愈玩家侧兼容：在原版 <see cref="PaperCutsPower.AfterDamageGiven"/> 返回的任务之后补上玩家持有者对敌方的最大生命扣减。
/// </summary>
/// <remarks>
/// <para>只包装 Task，不跳过原方法：敌方持有（咬人卷轴等）的原版「攻击玩家 → 玩家失去最大生命」完全保留；
/// 玩家持有者攻击敌方时原方法条件不命中（自然返回），随后由本补丁扣减目标最大生命；玩家攻击玩家（多人友伤）仍由原方法处理，避免双扣。</para>
/// <para>触发条件与原版对齐：<c>dealer == Owner</c>、<c>props.IsPoweredAttack()</c>、<c>result.UnblockedDamage &gt; 0</c>，
/// 目标换成敌方。层数复用 <see cref="PowerModel.Amount"/>，每次未被格挡的攻击命中都结算一次（多段攻击逐段触发，与原版一致）。</para>
/// <para>结算走 <see cref="CreatureCmd.LoseMaxHp"/>，因此原版的 1 点上限保护与死亡流程不变；只记日志，不向战斗流程抛异常。</para>
/// </remarks>
internal static class PaperCutsPlayerCompat
{
	private const string LogTag = "PaperCuts";

	[HarmonyPatch(typeof(PaperCutsPower), nameof(PaperCutsPower.AfterDamageGiven))]
	[PackPatch("shared.paper-cuts.player", "纸伤难愈：玩家持有者对敌方造成未被格挡攻击伤害时扣敌方最大生命", Optional = true)]
	private static class AfterDamageGivenPatch
	{
		[HarmonyPostfix]
		[HarmonyPriority(Priority.Low)]
		private static void Postfix(
			PaperCutsPower __instance,
			PlayerChoiceContext choiceContext,
			Creature? dealer,
			DamageResult result,
			ValueProp props,
			Creature target,
			ref Task __result)
		{
			if (!PaperCutsPlayerCompatRules.ShouldReduceEnemyMaxHp(
				__instance.Owner?.IsPlayer == true,
				ReferenceEquals(dealer, __instance.Owner),
				target.IsEnemy,
				props.IsPoweredAttack(),
				result.UnblockedDamage))
			{
				return;
			}

			__result = RunAfterAsync(__result, __instance, choiceContext, target);
		}

		private static async Task RunAfterAsync(Task original, PaperCutsPower power, PlayerChoiceContext choiceContext, Creature target)
		{
			// 原方法自身的异常仍照常向上传播，不能因为本兼容层而吞掉原版结算失败。
			await original;

			try
			{
				if (!target.IsAlive || target.MaxHp <= 0 || power.Amount <= 0)
				{
					return;
				}

				int amount = power.Amount;
				await CreatureCmd.LoseMaxHp(choiceContext, target, amount, null);
				PackLog.Info(LogTag, $"玩家持有的纸伤难愈生效：敌方因未被格挡的攻击伤害失去 {amount} 点最大生命（当前 {target.MaxHp}/{target.CurrentHp}）。");
			}
			catch (Exception ex)
			{
				PackLog.Warn(LogTag, $"player PaperCuts max-HP loss failed: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}
}

/// <summary>玩家持有纸伤难愈时的战斗内能力说明：原版说明是「这个生物对你造成伤害 → 你失去最大生命」，对玩家持有者是反的。</summary>
internal static class PaperCutsPlayerTooltip
{
	internal const string SmartDescriptionKey = "RZDIY_PAPER_CUTS_POWER.smartDescription";

	[HarmonyPatch(typeof(PowerModel), "get_SmartDescription")]
	[PackPatch("shared.paper-cuts.player-tooltip", "纸伤难愈：玩家持有时的能力说明", Optional = true)]
	private static class SmartDescriptionPatch
	{
		[HarmonyPostfix]
		private static void Postfix(PowerModel __instance, ref LocString __result)
		{
			try
			{
				// 仅替换玩家持有的可变实例；敌方/图鉴/关键词提示仍使用原版敌方视角说明。
				if (__instance is PaperCutsPower && __instance.IsMutable && __instance.Owner?.IsPlayer == true)
				{
					__result = new LocString("powers", SmartDescriptionKey);
				}
			}
			catch (Exception ex)
			{
				PackLog.Warn("PaperCuts", $"player PaperCuts tooltip override failed: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}
}
