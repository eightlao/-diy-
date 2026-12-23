using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens;

namespace HextechRunesrzdiy180;

/// <summary>本层每场战斗胜利后，固定掉落一个先古遗物，你无法跳过你的遗物选项</summary>
public sealed partial class RzdiyHex025Rune : RzdiyHexBatchRune, IHextechSharedCombatVictoryRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	// round139：文案「本层」= 当前幕。记录获得时所在 Act；进入下一幕即失效（给遗物/锁跳过一起失效）。
	// 旧存档没有此字段（-1）时用 FloorAddedToDeck 推断是否本幕获得，见 IsActiveInCurrentAct。
	// round156 多人修复：SaveIfNotTypeDefault 会把 ActIndex=0 当作 int 类型默认值而省略（0==default），
	// 非持有者反序列化后回到属性初始化值 -1，而持有者内存里是 0 → 回合开始 checksum 不同步。
	// 改用 SaveIfNotPropertyDefault：拿候选值与新建实例的属性默认值 -1 比较，0 会正常写入序列化。
	[SavedProperty(SerializationCondition.SaveIfNotPropertyDefault)]
	public int SavedActiveActIndex { get; set; } = -1;

	public override Task AfterObtained()
	{
		SavedActiveActIndex = Owner.RunState.CurrentActIndex;
		return Task.CompletedTask;
	}

	private bool IsActiveInCurrentAct()
	{
		var runState = Owner.RunState;
		if (SavedActiveActIndex >= 0)
		{
			return SavedActiveActIndex == runState.CurrentActIndex;
		}

		// round139 旧存档没有 SavedActiveActIndex（-1）：用 RelicCmd.Obtain 写入的 FloorAddedToDeck 与当前幕起始
		// TotalFloor（MapPointHistory 前几幕条目之和）对照，推断是否本幕获得。
		// round156：这里只判定、不回写字段。不同客户端调用 IsActiveInCurrentAct 的时机可能不同，
		// 在一边回写 SavedActiveActIndex 会让旧档迁移本身变成新的 state divergence 来源。
		int priorFloor = 0;
		var history = runState.MapPointHistory;
		for (int a = 0; a < runState.CurrentActIndex && a < history.Count; a++) priorFloor += history[a].Count;
		return FloorAddedToDeck >= priorFloor;
	}

	// 与 HextechSharedCombatVictoryRuneBase 相同口径：联机由 Mayhem 按玩家顺序统一调用，单机由自身 AfterCombatVictory 调用。
	public override Task AfterCombatVictory(CombatRoom room)
	{
		return IsNetworkMultiplayer() ? Task.CompletedTask : ApplySharedCombatVictory(room);
	}

	public Task ApplySharedCombatVictory(CombatRoom room)
	{
		if (Owner.Creature.IsDead)
		{
			return Task.CompletedTask;
		}

		if (!IsActiveInCurrentAct())
		{
			return Task.CompletedTask;
		}

		RelicModel? relic = PickAncientRelic(Owner);
		if (relic == null)
		{
			return Task.CompletedTask;
		}

		Flash();
		room.AddExtraReward(Owner, new RelicReward(relic.ToMutable(), Owner));
		return Task.CompletedTask;
	}

	// 先古遗物不在普通遗物池里，只能从各先古之民的“全部可能选项”里收集；按稳定哈希挑选，联机两端一致。
	private static RelicModel? PickAncientRelic(Player player)
	{
		IRunState runState = player.RunState;
		try
		{
			// 注意：EventOption.Relic 是 mutable clone（WithRelic 存的是 ToMutable）。
			// 直接把它作为候选再 relic.ToMutable() 会抛 MutableModelException，AfterCombatVictory 中断→战后卡死。
			// 这里先统一转回 canonical（ModelDb.GetById），Pick 后再在 ApplySharedCombatVictory 里 ToMutable 发放。
			List<RelicModel> pool = ModelDb.AllAncients
				.SelectMany(static ancient => ancient.AllPossibleOptions)
				.Select(static option => option.Relic)
				.OfType<RelicModel>()
				.Select(static relic => ModelDb.GetById<RelicModel>(relic.Id))
				.Where(static relic => relic.Rarity == RelicRarity.Ancient)
				.Where(relic => relic.IsAllowed(runState))
				.DistinctBy(static relic => relic.Id)
				.OrderBy(static relic => relic.Id.Entry, StringComparer.Ordinal)
				.ToList();
			if (pool.Count == 0)
			{
				pool = ModelDb.AllRelics
					.Where(static relic => relic.Rarity == RelicRarity.Ancient)
					.Where(relic => relic.IsAllowed(runState))
					.DistinctBy(static relic => relic.Id)
					.OrderBy(static relic => relic.Id.Entry, StringComparer.Ordinal)
					.ToList();
			}
			if (pool.Count == 0)
			{
				return null;
			}

			// round136：用户要求「同个遗物可以反复获取」——不再优先/限制为未持有，始终从完整先古遗物池抽；
			// 已持有的遗物仍在池内，可以连续多场战斗重复拿到（RelicCmd.Obtain/RelicReward 都允许重复持有）。
			List<RelicModel> candidates = pool;
			return HextechStableRandom.Pick(
				candidates,
				(RunState)runState,
				static relic => relic.Id.Entry,
				"rzdiy025-ancient-relic",
				HextechStableRandom.PlayerKey(player),
				runState.CurrentActIndex.ToString(),
				runState.TotalFloor.ToString());
		}
		catch (Exception)
		{
			return null;
		}
	}

	// “你无法跳过你的遗物选项”：原版没有单项锁跳 Hook，只有在 NRewardsScreen.TryEnableProceedButton 里才能决定
	// 跳过/继续按钮是否放行。这里在其 Postfix 后复核：仍存在未领取的 RelicReward 时禁用按钮；
	// 领走遗物后下一次 TryEnableProceedButton 会照常把按钮（乃至剩余奖励的“跳过”）放行。
	[HarmonyPatch(typeof(NRewardsScreen), "TryEnableProceedButton")]
	private static class RelicRewardCannotBeSkippedPatch
	{
		[HarmonyPostfix]
		private static void Postfix(NRewardsScreen __instance)
		{
			try
			{
				Traverse traverse = Traverse.Create(__instance);
				RewardsSet? rewardsSet = traverse.Field("_rewardsSet").GetValue<RewardsSet>();
				if (rewardsSet == null)
				{
					return;
				}

				bool hasActiveRune = false;
				foreach (RzdiyHex025Rune rune in rewardsSet.Player.Relics.OfType<RzdiyHex025Rune>())
				{
					if (rune.IsActiveInCurrentAct())
					{
						hasActiveRune = true;
						break;
					}
				}
				if (!hasActiveRune)
				{
					return;
				}

				bool hasUnclaimedRelicReward = rewardsSet.Rewards.Any(static reward => reward is RelicReward && !reward.SuccessfullySelected);
				if (!hasUnclaimedRelicReward)
				{
					return;
				}

				NProceedButton? proceedButton = traverse.Field("_proceedButton").GetValue<NProceedButton>();
				proceedButton?.Disable();
			}
			catch (Exception)
			{
			}
		}
	}
}
