using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Saves;

namespace HextechRunesrzdiy180;

/// <summary>获得铲子，你现在能在挖掘的时候挖掘出所有遗物，本层额外增加一层全是篝火的节点</summary>
public sealed partial class RzdiyHex062Rune : RzdiyHexBatchRune
{
	// 本层额外 +1 层全是篝火的节点：用 HextechNodeActMap.AppendRestSiteLayersBeforeBoss 在 Boss 前逐层追加；
	// 与极速追杀/会员卡共用同一 HextechNodeActMap 包装器（先 Elite 层，再 RestSite 层，最后会员卡商店）。选到时若尚在出生点则同 seed 重生本幕地图。
	private const string MapKey = "rdiy-062-rest-site";

	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Flash();
		if (Owner.GetRelic<Shovel>() == null)
		{
			await RelicBundleGrantHelper.GrantRelics(Owner, [typeof(Shovel)]);
		}

		await RefreshCurrentActMapAsync();
	}

	// 地图类效果在选海克斯时地图已生成：仍在出生点（未走过任何节点）时同 seed 重生本幕地图。
	private async Task RefreshCurrentActMapAsync()
	{
		try
		{
			RunState runState = (RunState)Owner.RunState;
			if (runState.Map is not (StandardActMap or HextechNodeActMap or SpoilsActMap or RzdiyExtraShopActMap))
			{
				return;
			}

			if (runState.VisitedMapCoords.Any(static coord => coord.row > 0))
			{
				return;
			}

			if (runState.CurrentMapCoord is { } coord && coord.row > 0)
			{
				return;
			}

			await RunManager.Instance.GenerateMap();
		}
		catch (Exception ex)
		{
			PackLog.Warn("RzdiyHex062", $"current act map refresh skipped: {ex.GetType().Name}: {ex.Message}");
		}
	}

	public override ActMap ModifyGeneratedMap(IRunState runState, ActMap map, int actIndex)
	{
		if (runState.Players.All(static p => p.GetRelic<RzdiyHex062Rune>() == null))
		{
			return map;
		}

		if (map is StandardActMap or SpoilsActMap)
		{
			// 先让本体三张地图海克斯照常叠加（含极速追杀 2 层 Elite），再由本枚符文额外补 1 层全是篝火的 RestSite 节点。
			// SpoilsActMap（藏宝图）也需要包一层 HextechNodeActMap 后才好追加节点（保留原 central Treasure 顺序）。
			map = HextechMapAugmentation.Apply(runState, map, actIndex);
		}

		HextechNodeActMap? nodeMap = map as HextechNodeActMap;
		if (nodeMap == null)
		{
			if (map is not (StandardActMap or SpoilsActMap))
			{
				return map;
			}

			nodeMap = new HextechNodeActMap(map);
		}

		AddRestSiteNodes(nodeMap);
		return nodeMap;
	}

	private static void AddRestSiteNodes(HextechNodeActMap map)
	{
		string layerKey = MapKey + "-layers";
		if (map.HasApplied(layerKey))
		{
			return;
		}

		// 2026-12-21：从“补 2 个火堆节点”改为“在 Boss 前追加 1 层全是篝火的节点”。
		// 与极速追杀用同一种逐层同列延伸：先由 HextechMapAugmentation.Apply 叠完 2 层 Elite，
		// 这里在其后继续叠 1 层 RestSite，最后才由 ModifyGeneratedMapLate 的会员卡商店接 Boss。
		int added = map.AppendRestSiteLayersBeforeBoss(1, layerKey);
		PackLog.Info("RzdiyHex062", $"extra rest-site layers added={added}");
	}



	// 挖掘：持有本符文时，候选池改为“所有遗物”（所有稀有度，含先古/事件/起始遗物，排除已持有与海克斯内容），
	// 不再走 RelicFactory 的遗物奖励稀有度权重。
	[PackPatch("rzdiy-hex062.dig-all-relics", "宝藏发掘", Hexes = [typeof(RzdiyHex062Rune)])]
	[HarmonyPatch(typeof(DigRestSiteOption), nameof(DigRestSiteOption.OnSelect))]
	private static class RzdiyHex062DigPatch
	{
		[HarmonyPrefix]
		private static bool Prefix(DigRestSiteOption __instance, ref Task<bool> __result)
		{
			Player? owner = typeof(RestSiteOption)
				.GetProperty("Owner", BindingFlags.Instance | BindingFlags.NonPublic)?
				.GetValue(__instance) as Player;
			if (owner?.GetRelic<RzdiyHex062Rune>() == null)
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

		int index = HextechStableRandom.Index(
			runState,
			candidates.Count,
			"rdiy-hex062-dig",
			HextechStableRandom.PlayerKey(player),
			runState.CurrentActIndex.ToString(),
			runState.TotalFloor.ToString());
		RelicModel relic = candidates[index];
		SaveManager.Instance.MarkRelicAsSeen(relic);
		await RelicCmd.Obtain(relic, player);
		return true;
	}

	// 2026-12-21：仅用 HextechRunesApi.IsHextechRelic 会漏掉「海克斯遗物」标签的 managed 内容
	// （尤其外部拓展包经 RegisterEventRelic 登记的事件遗物）。这里再取 HextechCatalog.IsHextechManagedRelic，
	// 把检视面板会显示「海克斯遗物」标签的遗物从挖掘池里全部隔离。
	private static bool IsHextechTaggedRelic(RelicModel relic)
	{
		if (relic is HextechRelicBase || HextechRunesApi.IsHextechRelic(relic))
		{
			return true;
		}

		try
		{
			if (_isHextechManagedRelicMethod == null)
			{
				Type? catalog = typeof(HextechRelicBase).Assembly.GetType("HextechRunes.HextechCatalog");
				_isHextechManagedRelicMethod = catalog?.GetMethod(
					"IsHextechManagedRelic",
					BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
					null,
					[typeof(RelicModel)],
					null);
			}

			return _isHextechManagedRelicMethod?.Invoke(null, [relic]) is true;
		}
		catch (Exception ex)
		{
			PackLog.Warn("RzdiyHex062", $"managed hextech relic check failed: {relic.Id.Entry} {ex.GetType().Name}: {ex.Message}");
			return false;
		}
	}

	private static MethodInfo? _isHextechManagedRelicMethod;

	private static List<RelicModel> BuildDigPool(Player player, RunState runState)
	{
		// 2026-12-21 round108：确认商店遗物（RelicRarity.Shop，31 种）本来就在 ModelDb.AllRelics 里；
		// 这里再把 Shop 稀有度显式并入候选（按 Id 去重，无行为变化，防上游以后把 AllRelics 的商店池拆出去）。
		// 仍保留 IsAllowed(runState)：Blitz 禁止名单 / 三幕末期下架等原版规则照旧生效。
		IEnumerable<RelicModel> shopCandidates = ModelDb.AllRelics
			.Where(static relic => relic.Rarity == RelicRarity.Shop);
		IEnumerable<RelicModel> digCandidates = ModelDb.AllRelics
			.Where(static relic => relic.Rarity != RelicRarity.None)
			.Concat(shopCandidates)
			.GroupBy(static relic => relic.Id)
			.Select(static group => group.First())
			.OrderBy(static relic => relic.Id.Entry, StringComparer.Ordinal);
		List<RelicModel> pool = [];
		foreach (RelicModel canonical in digCandidates)
		{
			if (IsHextechTaggedRelic(canonical)
				|| !canonical.IsAllowed(runState)
				|| player.Relics.Any(owned => owned.Id == canonical.Id))
			{
				continue;
			}

			RelicModel mutable = canonical.ToMutable();
			if (!RzdiyAncientRelicSupport.Prepare(mutable, player, runState))
			{
				continue;
			}

			pool.Add(mutable);
		}

		int shopCount = pool.Count(static relic => relic.Rarity == RelicRarity.Shop);
		PackLog.Info("RzdiyHex062", $"dig pool built: total={pool.Count} shop={shopCount}");
		if (shopCount == 0)
		{
			PackLog.Warn("RzdiyHex062", "dig pool contains 0 shop-rarity relics; check ModelDb.AllRelics / IsAllowed");
		}

		return pool;
	}
}
