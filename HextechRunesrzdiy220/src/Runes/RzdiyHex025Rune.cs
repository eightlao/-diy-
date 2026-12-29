using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens;

namespace HextechRunesrzdiy220;

/// <summary>「瓦库的收藏」（通用）：获得时所在的这一幕里，每场战斗胜利后额外掉落一个先古遗物（可以重复），并且不能跳过遗物奖励。</summary>
public sealed class RzdiyHex025Rune : PackHexRune, IHextechSharedCombatVictoryRune
{
	/// <summary>获得时所在的幕次，进入下一幕后失效；-1 表示存档里没有这一项。</summary>
	/// <remarks>第一幕的序号 0 是 int 默认值，不能用 SaveIfNotTypeDefault；也不能用 SaveIfNotPropertyDefault，
	/// 后者取属性默认值时会 new 一个遗物，AbstractModel 构造会因 ModelDb 已有同 ID 再次注册而抛 DuplicateModelException（2026-12-24 黑屏）。
	/// AlwaysSave 同时保存 0 与 -1：既联机一致，也不会触发属性默认值实例化。</remarks>
	[SavedProperty(SerializationCondition.AlwaysSave)]
	public int SavedActiveActIndex { get; set; } = -1;

	public override Task AfterObtained()
	{
		SavedActiveActIndex = Owner.RunState.CurrentActIndex;
		return Task.CompletedTask;
	}

	// 联机时由本体按玩家次序统一调用 ApplySharedCombatVictory。
	public override Task AfterCombatVictory(CombatRoom room)
	{
		return IsNetworkMultiplayer() ? Task.CompletedTask : ApplySharedCombatVictory(room);
	}

	public Task ApplySharedCombatVictory(CombatRoom room)
	{
		if (Owner.Creature.IsAlive && IsActiveInCurrentAct() && PickAncientRelic() is { } relic)
		{
			Flash();
			room.AddExtraReward(Owner, new RelicReward(relic, Owner));
		}

		return Task.CompletedTask;
	}

	private bool IsActiveInCurrentAct()
	{
		IRunState runState = Owner.RunState;
		if (SavedActiveActIndex >= 0)
		{
			return SavedActiveActIndex == runState.CurrentActIndex;
		}

		// 存档里没有幕次时按获得时的楼层推断。这里只判断、不写回：各端走到这里的时机不同，写回会造成不同步。
		int floorsInEarlierActs = runState.MapPointHistory.Take(runState.CurrentActIndex).Sum(static act => act.Count);
		return FloorAddedToDeck >= floorsInEarlierActs;
	}

	/// <summary>从各位先古之民可能给出的遗物里抽一件，已按玩家初始化，可以直接发放。</summary>
	/// <remarks>用 IsAllowedAtNeow 而不是只看 IsAllowed：涅奥的「万花筒」「卷轴盒」把角色卡池/卡牌解锁条件写在 IsAllowedAtNeow 里，
	/// 未满足时发放会在结算阶段出错；涅奥的骨头不覆写该条件（仍等价于基础 IsAllowed），未持有时照常进入抽取池。本海克斯可以重复获得先古遗物。</remarks>
	private RelicModel? PickAncientRelic()
	{
		RunState runState = (RunState)Owner.RunState;
		List<RelicModel> candidates = ModelDb.AllAncients
			.SelectMany(static ancient => ancient.AllPossibleOptions)
			.Select(static option => option.Relic?.CanonicalInstance)
			.OfType<RelicModel>()
			.Where(relic => relic.Rarity == RelicRarity.Ancient && relic.IsAllowedAtNeow(Owner))
			.DistinctBy(static relic => relic.Id)
			.ToList();
		while (candidates.Count > 0)
		{
			RelicModel picked = HextechStableRandom.Pick(
				candidates,
				runState,
				static relic => relic.Id.Entry,
				"rzdiy025-ancient-relic",
				HextechStableRandom.PlayerKey(Owner),
				runState.CurrentActIndex.ToString(),
				runState.TotalFloor.ToString());
			RelicModel relic = picked.ToMutable();

			// 有些先古遗物对当前玩家不可用（例如「古老牙齿」需要牌组里有可转化的初始牌；「树叶药膏」需要至少一张可转化的基础打击/防御），领取时会出错或空转。
			// 奖励又不能跳过，会卡在奖励界面，所以换一件。
			if (AncientRelicSetup.TryPrepare(relic, Owner, runState))
			{
				return relic;
			}

			candidates.Remove(picked);
		}

		return null;
	}

	/// <summary>还有遗物奖励没领取时，禁用奖励界面的跳过按钮。</summary>
	[HarmonyPatch(typeof(NRewardsScreen), "TryEnableProceedButton")]
	[PackPatch("rune.rzdiy-025.relic-not-skippable", "瓦库的收藏", Hexes = [typeof(RzdiyHex025Rune)])]
	private static class RelicNotSkippablePatch
	{
		[HarmonyPostfix]
		private static void Postfix(NRewardsScreen __instance)
		{
			if (VanillaMembers.RewardsScreenRewards?.GetValue(__instance) is RewardsSet rewards
				&& rewards.Player.Relics.OfType<RzdiyHex025Rune>().Any(static rune => rune.IsActiveInCurrentAct())
				&& rewards.Rewards.Any(static reward => reward is RelicReward && !reward.SuccessfullySelected)
				&& VanillaMembers.RewardsScreenProceedButton?.GetValue(__instance) is NProceedButton proceedButton)
			{
				proceedButton.Disable();
			}
		}
	}
}
