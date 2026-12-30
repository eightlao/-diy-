using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace HextechRunesrzdiy220;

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

	/// <summary>本机是否处于符文圆顶效果：我方 118 或敌方 167。只影响本机画面，因此按本机玩家判断。</summary>
	internal static bool IsHiddenForLocalPlayer()
	{
		if (RunManager.Instance?.DebugOnlyGetState() is not { } runState)
		{
			return false;
		}

		return LocalContext.GetMe(runState.Players)?.GetRelic<RzdiyHex118Rune>() != null
			|| EnemyHexState.IsActive<RzdiyHex167EnemyRune>(runState);
	}

	/// <summary>仅对敌方怪物且符文圆顶生效时剔除意图说明；敌方回合计牌与其它悬浮提示保持原样。</summary>
	internal static bool ShouldStripIntentHoverTips(bool hidden, bool isMonster)
	{
		return hidden && isMonster;
	}

	public override Task AfterObtained()
	{
		// 控制台补发/中途获得时，已显示的意图状态机面板也要立刻移除（仅兼容开关开启时生效）。
		IntentGraphRunicDomeCompat.DismissAllInstalled();
		return Task.CompletedTask;
	}

	[HarmonyPatch(typeof(NIntent), "UpdateVisuals")]
	[PackPatch("rune.rzdiy-118.intent-icon", "符文圆顶：隐藏敌人意图", Hexes = [typeof(RzdiyHex118Rune)], Optional = true)]
	private static class IntentIconPatch
	{
		[HarmonyPostfix]
		private static void Postfix(NIntent __instance)
		{
			if (VanillaMembers.IntentHolder?.GetValue(__instance) is not Control holder)
			{
				return;
			}

			// 失去本海克斯/换局后要恢复原样，否则意图会一直隐身（透明只会写不会读）。
			bool hidden = IsHiddenForLocalPlayer();
			holder.Modulate = hidden ? Colors.Transparent : Colors.White;
			if (hidden)
			{
				IntentGraphRunicDomeCompat.DismissAllInstalled();
			}
		}
	}


	/// <summary>鼠标悬停敌人时，原版 Creature.HoverTips 会把意图说明混在敌人悬浮提示里；符文圆顶生效时一并剔除，避免绕过意图图标隐藏。</summary>
	[HarmonyPatch(typeof(Creature), "get_HoverTips")]
	[PackPatch("rune.rzdiy-118.intent-tips", "符文圆顶：隐藏敌人悬浮提示中的意图", Hexes = [typeof(RzdiyHex118Rune)], Optional = true)]
	private static class IntentHoverTipsPatch
	{
		[HarmonyPostfix]
		private static void Postfix(Creature __instance, ref IEnumerable<IHoverTip> __result)
		{
			if (__result == null || !ShouldStripIntentHoverTips(IsHiddenForLocalPlayer(), __instance.IsMonster))
			{
				return;
			}

			try
			{
				ICombatState? combatState = __instance.CombatState;
				IReadOnlyList<AbstractIntent>? intents = __instance.Monster?.NextMove.Intents;
				if (combatState == null || intents == null || intents.Count == 0)
				{
					return;
				}

				HashSet<string> intentTipIds = [];
				foreach (AbstractIntent intent in intents)
				{
					if (intent.HasIntentTip)
					{
						intentTipIds.Add(intent.GetHoverTip(combatState.Allies, __instance).Id);
					}
				}

				if (intentTipIds.Count == 0)
				{
					return;
				}

				List<IHoverTip> filtered = [];
				bool removedAny = false;
				foreach (IHoverTip tip in __result)
				{
					if (tip is HoverTip hoverTip && intentTipIds.Contains(hoverTip.Id))
					{
						removedAny = true;
						continue;
					}

					filtered.Add(tip);
				}

				if (removedAny)
				{
					__result = filtered;
				}
			}
			catch (Exception ex)
			{
				PackLog.Warn("RzdiyHex118", $"过滤敌人意图悬浮提示失败：{ex.GetType().Name}: {ex.Message}");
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
