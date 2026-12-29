using MegaCrit.Sts2.Core.Hooks;

namespace HextechRunesrzdiy220;

/// <summary>最大生命归零的结算/复活兼容规则（纯逻辑，便于离线回归）。</summary>
internal static class ZeroMaxHpCompatRules
{
	/// <summary>玩家已死亡且 MaxHp&lt;=0 时，直接调用 Heal 会把 CurrentHp 截成 0；需要先把上限恢复到至少 1。</summary>
	internal static bool NeedsPlayerMaxHpRestore(bool isPlayer, bool isDead, int maxHp, decimal healAmount)
	{
		return isPlayer && isDead && maxHp <= 0 && healAmount > 0m;
	}

	/// <summary>敌方 MaxHp&lt;=0 时无法靠治疗复活；若留场原因只是不能恢复上限的复活能力（Illusion/Reattach/敌方同生共死），应按普通死亡移出战斗。</summary>
	internal static bool ShouldForceEnemyRemoval(bool isEnemy, int maxHp, bool hasKnownNonRestoringKeeper, bool hasOtherKeeper)
	{
		return isEnemy && maxHp <= 0 && hasKnownNonRestoringKeeper && !hasOtherKeeper;
	}
}

/// <summary>
/// 「最大生命归零」兼容：外部效果（其它模组/卡片）把一个生物的最大生命直接设为 0 时，避免玩家复活失败与敌人复活占场卡住结算。
/// 原版 LoseMaxHp 会把上限夹到 1，因此正常流程不会进入这些分支；仅在外部把 MaxHp 设为 0 时兜底。
/// </summary>
internal static class ZeroMaxHpCompat
{
	private const string LogTag = "ZeroMaxHpCompat";

	// 玩家复活（同生共死 187 / 原版战斗结束 ReviveBeforeCombatEnd / 其它模组复活）都走 CreatureCmd.Heal。
	// 死亡玩家 MaxHp=0 时 HealInternal 的 SetCurrentHpInternal 会把 CurrentHp 截回 0，永远无法复活；
	// 而多人局里战斗结束时没复活的玩家拿不到奖励/投不了下一幕票，整局会卡死。这里先把上限恢复 1 再继续原治疗。
	[HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.Heal), typeof(Creature), typeof(decimal), typeof(bool))]
	[PackPatch("shared.zero-max-hp.player-revive-heal", "最大生命归零：玩家复活治疗前先恢复最大生命")]
	private static class PlayerReviveHealPatch
	{
		[HarmonyPrefix]
		[HarmonyPriority(Priority.Low)]
		private static bool Prefix(Creature creature, decimal amount, bool playAnim, ref Task __result)
		{
			if (!ZeroMaxHpCompatRules.NeedsPlayerMaxHpRestore(creature.IsPlayer, creature.IsDead, creature.MaxHp, amount))
			{
				return true;
			}

			__result = RestoreMaxHpAndHealAsync(creature, amount, playAnim);
			return false;
		}

		private static async Task RestoreMaxHpAndHealAsync(Creature creature, decimal amount, bool playAnim)
		{
			try
			{
				PackLog.Warn(LogTag, $"dead player {creature.Player?.NetId} had max HP {creature.MaxHp}; restoring to 1 before heal {amount}.");
				await CreatureCmd.SetMaxHp(creature, 1m);
				if (creature.MaxHp <= 0)
				{
					PackLog.Warn(LogTag, $"could not restore max HP for player {creature.Player?.NetId}; skipping revive heal.");
					return;
				}

				await CreatureCmd.Heal(creature, amount, playAnim);
			}
			catch (Exception ex)
			{
				PackLog.Warn(LogTag, $"zero-max-HP revive heal failed: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}

	// 敌方复活占场兼容：IllusionPower（千面幻象）与 ReattachPower（千足虫接续）只靠 Heal 复活，
	// MaxHp=0 时永远回不来，但 ShouldCreatureBeRemovedFromCombatAfterDeath 仍返回 false，导致死敌人留在 Enemies 里、
	// 继续走行动状态机/等待复活，甚至挡住结算。仅当留场原因全是这些已知无法恢复上限的能力时才强制移出；
	// 存在 AdaptablePower/SteamEruptionPower 或其它模组复活能力时保持原判定（它们可能自行恢复 MaxHp）。
	[HarmonyPatch(typeof(Hook), nameof(Hook.ShouldCreatureBeRemovedFromCombatAfterDeath), typeof(ICombatState), typeof(Creature))]
	[PackPatch("shared.zero-max-hp.enemy-death-removal", "最大生命归零：无法恢复上限的复活占场敌人按死亡移出")]
	private static class EnemyZeroMaxHpRemovalPatch
	{
		[HarmonyPostfix]
		private static void Postfix(ICombatState combatState, Creature creature, ref bool __result)
		{
			if (__result || creature.Side != CombatSide.Enemy || creature.MaxHp > 0)
			{
				return;
			}

			try
			{
				bool hasKnown = false;
				bool hasOther = false;
				foreach (AbstractModel listener in combatState.IterateHookListeners())
				{
					if (listener.ShouldCreatureBeRemovedFromCombatAfterDeath(creature))
					{
						continue;
					}

					if (listener is IllusionPower or ReattachPower or RzdiyHex186EnemyPower)
					{
						hasKnown = true;
					}
					else
					{
						hasOther = true;
					}
				}

				if (ZeroMaxHpCompatRules.ShouldForceEnemyRemoval(true, creature.MaxHp, hasKnown, hasOther))
				{
					__result = true;
					PackLog.Info(LogTag, "enemy died at max HP 0 with a non-restoring revive power; removing from combat to keep settlement safe.");
				}
			}
			catch (Exception ex)
			{
				PackLog.Warn(LogTag, $"zero-max-HP enemy removal check failed: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}
}
