namespace HextechRunesrzdiy180;

/// <summary>卡牌可以无限强化（同more upgrade），每一场普通/精英/首领战胜利后，随机升级一/二/三张牌。</summary>
public sealed partial class RzdiyHex092Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	private const int UpgradeLevelCap = int.MaxValue;

	private int _victoryOrdinal;

	// 无限强化（同 more upgrade）：借鉴 HextechStarterUpgradeHooks 的多级升级做法，把持有者的卡牌 MaxUpgradeLevel 放宽到 int.MaxValue。
	// 原版 MaxUpgradeLevel>1 时标题会显示「牌名+n」并按 OnUpgrade 逐级成长。
	// 反序列化时 Owner 尚为空（逐级 UpgradeInternal 会触发 setter 上限检查），用 AsyncLocal 标记放行历史等级。
	private static readonly AsyncLocal<int> DeserializationDepth = new();

	// round150：DowngradeInternal 作用域：仅当 092 已不在场且该牌等级已超原版 MaxUpgradeLevel 时 +1 放宽。
	private static readonly AsyncLocal<int> DowngradeGraceDepth = new();

	private static int CapUpgradeLevel(int current)
	{
		return Math.Max(current, UpgradeLevelCap);
	}

	public override Task AfterCombatVictory(CombatRoom room)
	{
		if (Owner.Creature.IsDead)
		{
			return Task.CompletedTask;
		}

		int count = room.RoomType switch
		{
			RoomType.Monster => 1,
			RoomType.Elite => 2,
			RoomType.Boss => 3,
			_ => 0
		};
		if (count <= 0)
		{
			return Task.CompletedTask;
		}

		List<CardModel> upgradable = Owner.Deck.Cards.Where(static card => card.IsUpgradable).ToList();
		if (upgradable.Count == 0)
		{
			return Task.CompletedTask;
		}

		int ordinal = _victoryOrdinal++;
		List<CardModel> chosen = HextechStableRandom.PickDistinct(
			upgradable,
			count,
			(RunState)Owner.RunState,
			static card => card.Id.Entry,
			"rzdiy-hex092-victory-upgrade",
			HextechStableRandom.PlayerKey(Owner),
			Owner.RunState.CurrentActIndex.ToString(),
			Owner.RunState.ActFloor.ToString(),
			room.RoomType.ToString(),
			ordinal.ToString());
		if (chosen.Count == 0)
		{
			return Task.CompletedTask;
		}

		Flash();
		foreach (CardModel card in chosen)
		{
			CardCmd.Upgrade(card);
		}

		return Task.CompletedTask;
	}

	[HarmonyPatch(typeof(CardModel), nameof(CardModel.MaxUpgradeLevel), MethodType.Getter)]
	[PackPatch("rzdiy-hex092.unlimited-upgrade", "登神长阶", Hexes = [typeof(RzdiyHex092Rune)])]
	private static class MaxUpgradeLevelPatch
	{
		[HarmonyPostfix]
		private static void Postfix(CardModel __instance, ref int __result)
		{
			if (__result <= 0 || __instance.IsCanonical)
			{
				return;
			}

			// round150：092 被潘多拉/质变移除后，留下 CurrentUpgradeLevel > 基础上限的历史高等级牌。
			// 随机降级的 DowngradeInternal 会先清0再逐级 UpgradeInternal；这里在降级前缀开的小窗口内放宽到
			// 当前等级+1，让原版能安全降一级（此前会在 setter 的 max 检查处抛 InvalidOperationException）。
			if (DowngradeGraceDepth.Value > 0)
			{
				__result = Math.Max(__result, __instance.CurrentUpgradeLevel == int.MaxValue ? int.MaxValue : __instance.CurrentUpgradeLevel + 1);
				return;
			}

			Player? owner;
			try
			{
				owner = __instance.Owner;
			}
			catch (Exception)
			{
				return;
			}

			if (owner == null)
			{
				if (DeserializationDepth.Value > 0)
				{
					__result = CapUpgradeLevel(__result);
				}

				return;
			}

			if (HasUnlimitedUpgradeRune(owner))
			{
				__result = CapUpgradeLevel(__result);
			}
			else
			{
				// round150：失去 092 后历史高等级牌「以当前等级为上限」（不再增长，标题仍显示 +N；
				// 否则 MaxUpgradeLevel 回落到1，既显示成 + 又会在随机降级时越界）。
				__result = Math.Max(__result, __instance.CurrentUpgradeLevel);
			}
		}

		// round150：去掉 Godot.Engine.GetProcessFrames 帧缓存：MaxUpgradeLevel 是高频 getter，但直接
		// owner.GetRelic 只是一次很小的遗物表查找（本体 starter-upgrade 同款），还避免在无 Godot native 的
		// 测试/校验场景调用 Engine 静态构造崩溃。
		private static bool HasUnlimitedUpgradeRune(Player owner)
		{
			return owner.GetRelic<RzdiyHex092Rune>() != null;
		}
	}

	[HarmonyPatch(typeof(CardModel), nameof(CardModel.FromSerializable), typeof(SerializableCard))]
	[PackPatch("rzdiy-hex092.unlimited-upgrade-load", "登神长阶", Hexes = [typeof(RzdiyHex092Rune)])]
	private static class FromSerializablePatch
	{
		[HarmonyPrefix]
		private static void Prefix()
		{
			DeserializationDepth.Value++;
		}

		[HarmonyFinalizer]
		private static Exception? Finalizer(Exception? __exception)
		{
			DeserializationDepth.Value = Math.Max(0, DeserializationDepth.Value - 1);
			return __exception;
		}
	}


	// round150：失去 092 后的高等级“历史牌”遇随机降级（镜中倒影/Wongo/敌方升级海克斯）时，
	// 原版 DowngradeInternal 清0后补 num 级会在 CurrentUpgradeLevel setter 撞 MaxUpgradeLevel=1 抛异常。
	// 只在「无 092 且 CurrentUpgradeLevel > 原版 Max」时开一个前缀窗口放宽 +1，退出后恢复正常上限。
	[HarmonyPatch(typeof(CardModel), nameof(CardModel.DowngradeInternal), typeof(int))]
	[PackPatch("rzdiy-hex092.orphan-downgrade-grace", "登神长阶", Hexes = [typeof(RzdiyHex092Rune)])]
	private static class OrphanHighLevelDowngradePatch
	{
		[HarmonyPrefix]
		private static void Prefix(CardModel __instance, out bool __state)
		{
			__state = false;
			if (__instance.IsCanonical)
			{
				return;
			}

			Player? owner;
			try
			{
				owner = __instance.Owner;
			}
			catch (Exception)
			{
				return;
			}

			if (owner == null || owner.GetRelic<RzdiyHex092Rune>() != null)
			{
				return;
			}

			// 无 092 但牌仍是 >1 级（失去符文前的历史等级）：在降级窗口内放行，否则 DowngradeInternal 的
			// 清零重放循环会在 setter 的 MaxUpgradeLevel 检查处抛 InvalidOperationException。
			if (__instance.CurrentUpgradeLevel > 1)
			{
				__state = true;
				DowngradeGraceDepth.Value++;
			}
		}

		[HarmonyFinalizer]
		private static Exception? Finalizer(bool __state, Exception? __exception)
		{
			if (__state)
			{
				DowngradeGraceDepth.Value = Math.Max(0, DowngradeGraceDepth.Value - 1);
			}

			return __exception;
		}
	}
}
