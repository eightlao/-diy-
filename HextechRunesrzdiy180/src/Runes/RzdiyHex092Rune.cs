namespace HextechRunesrzdiy180;

/// <summary>「登神长阶」（通用）：你的牌可以无限次升级；战胜普通敌人、精英、首领后，分别随机升级 1、2、3 张牌。</summary>
public sealed class RzdiyHex092Rune : PackHexRune
{
	private static readonly HextechScopedDepthGuard LoadingCard = new();
	private static readonly HextechScopedDepthGuard DowngradingOrphan = new();

	private int _victoryOrdinal;

	public override Task AfterCombatVictory(CombatRoom room)
	{
		int count = room.RoomType switch
		{
			RoomType.Monster => 1,
			RoomType.Elite => 2,
			RoomType.Boss => 3,
			_ => 0
		};
		List<CardModel> upgradable = Owner.Deck.Cards.Where(static card => card.IsUpgradable).ToList();
		if (Owner.Creature.IsDead || count == 0 || upgradable.Count == 0)
		{
			return Task.CompletedTask;
		}

		List<CardModel> chosen = HextechStableRandom.PickDistinct(
			upgradable,
			count,
			(RunState)Owner.RunState,
			HextechStableRandom.CardKey,
			"rzdiy-hex092-victory-upgrade",
			HextechStableRandom.PlayerKey(Owner),
			Owner.RunState.CurrentActIndex.ToString(),
			Owner.RunState.ActFloor.ToString(),
			room.RoomType.ToString(),
			_victoryOrdinal++.ToString());
		Flash();
		foreach (CardModel card in chosen)
		{
			CardCmd.Upgrade(card);
		}

		return Task.CompletedTask;
	}

	/// <remarks>
	/// 等级上限大于 1 时原版会自动显示“牌名+N”并逐级成长。本体的起始牌升级只在上限仍是 1 时放宽到 999，
	/// 必须排在它后面，否则保住已有等级的那一步会让它误以为上限已经放宽过。
	/// </remarks>
	[HarmonyPatch(typeof(CardModel), nameof(CardModel.MaxUpgradeLevel), MethodType.Getter)]
	[PackPatch("rune.rzdiy-092.unlimited-upgrade", "登神长阶", Hexes = [typeof(RzdiyHex092Rune)])]
	private static class MaxUpgradeLevelPatch
	{
		[HarmonyPostfix]
		[HarmonyAfter(PackPatcher.HextechRunesHarmonyId)]
		private static void Postfix(CardModel __instance, ref int __result)
		{
			// 规范模型没有 Owner，读取会抛异常；上限为 0 的牌本来就不能升级。
			if (__result <= 0 || __instance.IsCanonical)
			{
				return;
			}

			if (DowngradingOrphan.IsActive)
			{
				__result = Math.Max(__result, __instance.CurrentUpgradeLevel + 1);
			}
			else if (__instance.Owner is not { } owner)
			{
				if (LoadingCard.IsActive)
				{
					__result = int.MaxValue;
				}
			}
			else
			{
				// 失去本海克斯后，已有的高等级以当前等级为上限，不再增长。
				__result = owner.GetRelic<RzdiyHex092Rune>() != null
					? int.MaxValue
					: Math.Max(__result, __instance.CurrentUpgradeLevel);
			}
		}
	}

	/// <remarks>读档时先逐级升回存档里的等级，之后才指定 Owner。这期间查不到海克斯，不放宽上限的话第 2 级就会抛异常，存档读不出来。</remarks>
	[HarmonyPatch(typeof(CardModel), nameof(CardModel.FromSerializable), typeof(SerializableCard))]
	[PackPatch("rune.rzdiy-092.unlimited-upgrade-load", "登神长阶", Hexes = [typeof(RzdiyHex092Rune)])]
	private static class LoadCardPatch
	{
		[HarmonyPrefix]
		private static void Prefix()
		{
			LoadingCard.Enter();
		}

		[HarmonyFinalizer]
		private static void Finalizer()
		{
			LoadingCard.Exit();
		}
	}

	/// <remarks>
	/// 降级时原版先把等级清零，再逐级升到目标等级。没有本海克斯时上限跟着当前等级一起归零，升到第 2 级就会抛异常，
	/// 所以降级期间把上限放宽到“当前等级 + 1”，刚好够原版升回去。
	/// </remarks>
	[HarmonyPatch(typeof(CardModel), nameof(CardModel.DowngradeInternal), typeof(int))]
	[PackPatch("rune.rzdiy-092.orphan-downgrade", "登神长阶", Hexes = [typeof(RzdiyHex092Rune)])]
	private static class OrphanDowngradePatch
	{
		[HarmonyPrefix]
		private static void Prefix(CardModel __instance, out bool __state)
		{
			__state = !__instance.IsCanonical
				&& __instance.CurrentUpgradeLevel > 1
				&& __instance.Owner?.GetRelic<RzdiyHex092Rune>() == null;
			if (__state)
			{
				DowngradingOrphan.Enter();
			}
		}

		[HarmonyFinalizer]
		private static void Finalizer(bool __state)
		{
			if (__state)
			{
				DowngradingOrphan.Exit();
			}
		}
	}
}
