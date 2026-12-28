using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Saves;

namespace HextechRunesrzdiy220;

/// <summary>「宝藏发掘」（通用，黄金）：拾起时获得铲子；挖掘能挖出所有遗物；每幕地图在首领前多一层篝火。</summary>
public sealed class RzdiyHex062Rune : PackHexRune
{
	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Flash();
		if (Owner.GetRelic<Shovel>() == null)
		{
			await RelicBundleGrantHelper.GrantRelics(Owner, [typeof(Shovel)]);
		}

		await MapAugmentation.RefreshCurrentActAsync((RunState)Owner.RunState);
	}

	public override ActMap ModifyGeneratedMap(IRunState runState, ActMap map, int actIndex)
	{
		return MapAugmentation.Apply(runState, map);
	}

	/// <remarks>原版挖掘的候选池写死在选项里，没有 Hook；只在持有本海克斯时接管。</remarks>
	[HarmonyPatch(typeof(DigRestSiteOption), nameof(DigRestSiteOption.OnSelect))]
	[PackPatch("rune.rzdiy-062.dig-all-relics", "宝藏发掘", Hexes = [typeof(RzdiyHex062Rune)], CopiesVanillaLogic = true)]
	private static class DigAnyRelicPatch
	{
		[HarmonyPrefix]
		[HarmonyPriority(Priority.Low)]
		private static bool Prefix(DigRestSiteOption __instance, ref Task<bool> __result)
		{
			if (VanillaMembers.RestSiteOptionOwner?.GetValue(__instance) is not Player owner || owner.GetRelic<RzdiyHex062Rune>() == null)
			{
				return true;
			}

			__result = DigAnyRelicAsync(owner);
			return false;
		}
	}

	private static async Task<bool> DigAnyRelicAsync(Player player)
	{
		RunState runState = (RunState)player.RunState;
		List<RelicModel> candidates = BuildDigPool(player, runState);
		if (candidates.Count == 0)
		{
			return false;
		}

		RelicModel relic = candidates[HextechStableRandom.Index(
			runState,
			candidates.Count,
			"rdiy-hex062-dig",
			HextechStableRandom.PlayerKey(player),
			runState.CurrentActIndex.ToString(),
			runState.TotalFloor.ToString())];
		SaveManager.Instance.MarkRelicAsSeen(relic);
		await RelicCmd.Obtain(relic, player);
		return true;
	}

	/// <summary>所有稀有度的遗物，含先古、事件、商店和起始遗物；不含海克斯内容、已持有的和本局不允许的。</summary>
	/// <remarks>用 IsAllowedAtNeow 而不是只看 IsAllowed：涅奥的「万花筒」「卷轴盒」把角色卡池/卡牌解锁条件写在 IsAllowedAtNeow 里，
	/// 未满足时挖出会在发放阶段出错；涅奥的骨头不覆写该条件，未持有时照常可挖出。</remarks>
	private static List<RelicModel> BuildDigPool(Player player, RunState runState)
	{
		HashSet<ModelId> owned = player.Relics.Select(static relic => relic.Id).ToHashSet();
		return ModelDb.AllRelics
			.Where(relic => relic.Rarity != RelicRarity.None
				&& !IsHextechContent(relic)
				&& relic.IsAllowedAtNeow(player)
				&& !owned.Contains(relic.Id))
			.DistinctBy(static relic => relic.Id)
			.OrderBy(static relic => relic.Id.Entry, StringComparer.Ordinal)
			.Select(static relic => relic.ToMutable())
			.Where(relic => AncientRelicSetup.TryPrepare(relic, player, runState))
			.ToList();
	}

	// 公开接口认不出其他拓展包登记的事件遗物，再用本体检视界面判断“海克斯遗物”标签的入口补一次。
	private static bool IsHextechContent(RelicModel relic)
	{
		return relic is HextechRelicBase
			|| HextechRunesApi.IsHextechRelic(relic)
			|| HextechInternals.IsHextechManagedRelic?.Invoke(relic) == true;
	}
}
