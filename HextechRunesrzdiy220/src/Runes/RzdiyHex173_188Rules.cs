namespace HextechRunesrzdiy220;

/// <summary>「毒蛇之吻」的纯规则（不依赖战斗，便于单测）。</summary>
internal static class ViperKissRules
{
	internal static decimal PoisonAmount => 3m;

	/// <summary>
	/// 每场战斗只触发一次；只有有来源且真正有未被格挡的伤害才触发。
	/// 被完全格挡的 0 伤害、无来源的毒伤/纯扣血（避免毒结算中途加毒放大同一轮毒伤）不触发。
	/// </summary>
	internal static bool ShouldTrigger(bool alreadyTriggeredThisCombat, int unblockedDamage, bool hasSource)
	{
		return !alreadyTriggeredThisCombat && unblockedDamage > 0 && hasSource;
	}
}

/// <summary>「同生共死」（玩家）的纯规则：复活时机、复活血量与是否触发。</summary>
internal static class SharedLifeReviveRules
{
	internal static decimal ReviveHpFraction => 0.25m;

	/// <summary>本包在敌方回合收尾时复活；此时距下一次玩家方回合开始只有切侧，复活者可完整参与回合开始流程。</summary>
	internal static bool ShouldReviveAtSideEnd(CombatSide side)
	{
		return side == CombatSide.Enemy;
	}

	/// <summary>至少有一名玩家存活、至少有一名玩家死亡，且场上还留有持有者时才尝试复活。</summary>
	internal static bool ShouldAttemptRevive(bool hasHolder, bool anyPlayerAlive, bool anyDeadPlayer)
	{
		return hasHolder && anyPlayerAlive && anyDeadPlayer;
	}

	/// <summary>复活后至少要恢复到角色基础充能球栏位数（上限 10）；死亡清空栏位后按差额补。</summary>
	internal static int MissingBaseOrbCapacity(int baseOrbSlots, int currentCapacity)
	{
		int baseSlots = Math.Clamp(baseOrbSlots, 0, 10);
		int current = Math.Clamp(currentCapacity, 0, 10);
		return Math.Max(0, baseSlots - current);
	}

	/// <summary>
	/// 复活前要保证的最大生命：Heal 的 SetCurrentHpInternal 会把当前生命夹到 MaxHp，
	/// 若死亡玩家 MaxHp 被外部效果降为 0，任何治疗都只能回到 0 而无法复活；先把上限恢复到至少 1。
	/// </summary>
	internal static int RevivableMaxHp(int maxHp)
	{
		return Math.Max(1, maxHp);
	}

	/// <summary>
	/// 敌方同生共死是否值得进入/保留复活等待：只有生命上限仍为正且还有别的存活敌人才可能靠 Heal 复活。
	/// MaxHp 归零后治疗无法把 CurrentHp 抬回 1，继续等待只会让死敌人留在 Enemies 里占场。
	/// </summary>
	internal static bool CanBeginLifeLinkRevive(int maxHp, bool hasOtherAliveEnemy)
	{
		return maxHp > 0 && hasOtherAliveEnemy;
	}

	/// <summary>生命上限的 25% 向上取整，且至少复活到 1 点生命（调用方需先把 MaxHp 恢复到至少 1）。</summary>
	internal static decimal ReviveHp(int maxHp)
	{
		return Math.Max(1m, Math.Ceiling(maxHp * ReviveHpFraction));
	}
}
