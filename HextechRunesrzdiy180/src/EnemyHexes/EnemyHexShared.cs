using System.Collections;

namespace HextechRunesrzdiy180;

/// <summary>外部敌方海克斯（公开 API RegisterEnemyHex）的 Power / 监测桥。
/// 展示遗物复用同名玩家海克斯（RareTreasureRune / GoldRichesRune / BombardierRune）；
/// 实际效果：RareTreasure 用 Hook.ShouldGenerateTreasure postfix；GoldRiches 用 PlayerCmd.GainGold prefix；
/// Bombardier 用施加到每个敌人身上的 PowerModel.AfterCurrentHpChanged。所有活动检测都经反射读本体的 HextechMayhemModifier。</summary>
internal static class PackEnemyHexState
{
	private static readonly Dictionary<Type, int> KindsByDisplayType = new();
	private static bool _loaded;

	internal static int? FindKind(Type displayRelicType)
	{
		try
		{
			Assembly baseAsm = typeof(HextechRelicBase).Assembly;
			Type? registryType = baseAsm.GetType("HextechRunes.HextechContentRegistry");
			object? metadata = registryType?.GetProperty("MonsterHexMetadata", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null);
			object? dictObj = metadata?.GetType().GetProperty("ExternalByKind")?.GetValue(metadata);
			if (dictObj is IDictionary dict)
			{
				foreach (DictionaryEntry entry in dict)
				{
					object? value = entry.Value;
					object? registration = value?.GetType().GetProperty("Registration")?.GetValue(value);
					if (registration?.GetType().GetProperty("DisplayRelicType")?.GetValue(registration) is Type type
						&& type == displayRelicType) return Convert.ToInt32(entry.Key);
				}
			}
		}
		catch (Exception ex) { PackLog.Warn("EnemyHex", $"FindKind failed: {ex.GetType().Name}: {ex.Message}"); }
		return null;
	}

	internal static bool IsActive(IRunState? runState, Type displayRelicType)
	{
		if (runState == null) return false;
		try
		{
			int kind = FindKind(displayRelicType) ?? 0;
			if (kind == 0) return false;
			Type? modifierType = typeof(HextechRelicBase).Assembly.GetType("HextechRunes.HextechMayhemModifier");
			if (modifierType == null) return false;
			MethodInfo? findIn = modifierType.GetMethod("FindIn", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			object? modifier = findIn?.Invoke(null, [runState]);
			if (modifier == null) return false;
			object? active = modifierType.GetMethod("GetActiveMonsterHexes", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.Invoke(modifier, null);
			if (active is IEnumerable list)
			{
				foreach (object? value in list)
					if (Convert.ToInt32(value) == kind) return true;
			}
		}
		catch (Exception ex) { PackLog.Warn("EnemyHex", $"IsActive failed: {ex.GetType().Name}: {ex.Message}"); }
		return false;
	}
}

// ============================================================================
// 第 7 组：13 条「敌方海克斯」（RzdiyBatchEnemyCatalog.RegisterAll 统一登记）。
//
// 展示遗物：
//   036 认知偏差 → 复用 RzdiyHex035Rune     042 弱击 → 复用 RzdiyHex041Rune
//   044 超前消费 → 复用 RzdiyHex043Rune     048 谁选的硫磺！→ 复用 RzdiyHex047Rune
//   095 安东尼的怨恨 → 复用 RzdiyHex096Rune  120 孤注一掷 → 复用 RzdiyHex119Rune
//   121 自动防御 → 复用 RzdiyHex110Rune      128 撵轧 → 复用 RzdiyHex127Rune
//   140 强力护盾 → 专用展示 RzdiyHex140Rune   146 能量汲取 → 复用 RzdiyHex145Rune
//   124 祸不单行 / 125 痛苦永存 / 126 黑蜡烛 → 新建展示用 RelicModel（RzdiyHex12xEnemyRune）。
//
// 强度档位（amountAct1/2/3）见 RzdiyBatchEnemyCatalog 各项注释。
// ============================================================================

/// <summary>13 条敌方海克斯共用的小工具。</summary>
internal static class RzdiyEnemyHexShared
{
	internal const string MainRelicImages = "res://HextechRunes/images/relics/";

	/// <summary>
	/// 同一个敌方海克斯会给每个敌人各施加一份 Power；全局类效果（改玩家、全局计数）只允许由
	/// “存活、带这个 Power 的敌人中 CombatId 最小者”执行一次，避免按敌人数重复结算。
	/// </summary>
	internal static bool IsLeadInstance<T>(PowerModel self) where T : PowerModel
	{
		ICombatState? combatState = self.Owner.CombatState;
		if (combatState == null)
		{
			return false;
		}

		uint selfId = self.Owner.CombatId ?? uint.MaxValue;
		foreach (Creature enemy in combatState.Enemies)
		{
			if (!enemy.IsAlive || enemy.GetPower<T>() == null)
			{
				continue;
			}

			if ((enemy.CombatId ?? uint.MaxValue) < selfId)
			{
				return false;
			}
		}

		return true;
	}

	internal static IEnumerable<Player> GetAlivePlayers(ICombatState combatState)
	{
		return combatState.Players.Where(static player => !player.Creature.IsDead);
	}

	internal static int TierValue(IRunState runState, int act1, int act2, int act3)
	{
		int tier = Math.Clamp(runState.CurrentActIndex + 1, 1, 3);
		return tier == 1 ? act1 : tier == 2 ? act2 : act3;
	}

	internal static CardModel CreateRandomStatusCard(ICombatState combatState, Player player, int index)
	{
		return index switch
		{
			0 => combatState.CreateCard<Burn>(player),
			1 => combatState.CreateCard<Dazed>(player),
			2 => combatState.CreateCard<Slimed>(player),
			3 => combatState.CreateCard<Wound>(player),
			_ => combatState.CreateCard<MegaCrit.Sts2.Core.Models.Cards.Void>(player)
		};
	}
}
