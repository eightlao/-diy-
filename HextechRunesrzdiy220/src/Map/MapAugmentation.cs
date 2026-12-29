using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Hooks;

namespace HextechRunesrzdiy220;

/// <summary>地图类海克斯（稀世珍宝、极速追杀、探索者、宝藏发掘）的统一改图入口。</summary>
/// <remarks>
/// 任何一个持有者的 <c>ModifyGeneratedMap</c> 都会一次做完全队的改动，先后固定为
/// 宝箱 → 精英层 → 未知节点 → 篝火层，与持有者和获得顺序无关。「会员卡」的商店由它自己在 Late 阶段接在最外面。
/// 每幕新生成地图都会走 <c>ModifyGeneratedMap</c> → <c>Apply</c>，所以 062 的篝火层对后续幕同样生效：
/// 本幕在幕初获得时由 <c>RefreshCurrentActAsync</c> 用同种子重生成；读档恢复的当前幕地图已含保存时的改动，
/// 后续幕在首次生成/被刷新时同样走 <c>Apply</c>。
/// </remarks>
internal static class MapAugmentation
{
	internal const string LogTag = "Map";

	private const string RareTreasureKey = "rare-treasure";
	private const string RapidHuntKey = "rapid-hunt";
	private const string ExplorerKey = "explorer";
	internal const string RestSiteKey = "rest-site";
	private const string EnemyRapidHuntKey = "enemy-rapid-hunt";

	private const int ExtraTreasureNodes = 18;
	private const int ExtraEliteLayers = 2;
	private const int ExtraUnknownNodes = 2;
	internal const int ExtraRestSiteLayers = 1;

	internal static ActMap Apply(IRunState runState, ActMap map)
	{
		if (map is not (StandardActMap or SpoilsActMap) || !GetRequiredKeys(runState).Any())
		{
			return map;
		}

		HashSet<string> keys = GetRequiredKeys(runState).ToHashSet(StringComparer.Ordinal);
		AugmentedActMap result = new(map);
		if (keys.Contains(RareTreasureKey))
		{
			AddTreasures((RunState)runState, map, result);
		}

		if (keys.Contains(RapidHuntKey))
		{
			result.AppendLayersBeforeBoss(MapPointType.Elite, ExtraEliteLayers, RapidHuntKey);
		}

		if (keys.Contains(EnemyRapidHuntKey))
		{
			result.AppendLayersBeforeBoss(MapPointType.Elite, 1, EnemyRapidHuntKey);
		}

		if (keys.Contains(ExplorerKey))
		{
			result.AppendNodesBeforeBoss(MapPointType.Unknown, ExtraUnknownNodes, ExplorerKey);
		}

		if (keys.Contains(RestSiteKey))
		{
			result.AppendLayersBeforeBoss(MapPointType.RestSite, ExtraRestSiteLayers, RestSiteKey);
		}

		return result;
	}

	/// <summary>
	/// 海克斯在本幕地图生成之后才选。还没离开出生点时，用同一个种子重新生成本幕地图，让刚拿到的地图类海克斯立即生效。
	/// </summary>
	/// <returns>地图是否重新生成过。</returns>
	internal static async Task<bool> RefreshCurrentActAsync(RunState runState)
	{
		if (!IsAtActStart(runState) || IsUpToDate(runState))
		{
			return false;
		}

		PackLog.Info(LogTag, $"Regenerating the act {runState.CurrentActIndex} map for newly obtained map hexes.");
		await RunManager.Instance.GenerateMap();
		return true;
	}

	private static bool IsAtActStart(RunState runState)
	{
		return runState.VisitedMapCoords.All(static coord => coord.row <= 0)
			&& (runState.CurrentMapCoord is not { } current || current.row <= 0);
	}

	private static bool IsUpToDate(RunState runState)
	{
		string[] required = GetRequiredKeys(runState).ToArray();
		bool needsShop = RzdiyHex115Rune.IsOwnedByAnyPlayer(runState);
		return runState.Map switch
		{
			// 读档得到的地图不记录做过哪些改动，有地图类海克斯时一律重新生成；种子相同，已有的部分不会变。
			StandardActMap or SpoilsActMap or SavedActMap => required.Length == 0 && !needsShop,
			AugmentedActMap augmented => !needsShop && required.All(augmented.HasApplied),
			ExtraShopActMap withShop => required.All(withShop.HasApplied),

			// 其他来源的特殊地图不改。
			_ => true
		};
	}

	private static IEnumerable<string> GetRequiredKeys(IRunState runState)
	{
		if (IsOwned<RareTreasureRune>(runState))
		{
			yield return RareTreasureKey;
		}

		if (IsOwned<RapidHuntRune>(runState))
		{
			yield return RapidHuntKey;
		}

		if (EnemyHexState.IsActive<RzdiyHex172EnemyRune>(runState))
		{
			yield return EnemyRapidHuntKey;
		}

		if (IsOwned<ExplorerRune>(runState))
		{
			yield return ExplorerKey;
		}

		if (IsOwned<RzdiyHex062Rune>(runState))
		{
			yield return RestSiteKey;
		}
	}

	private static bool IsOwned<TRune>(IRunState runState) where TRune : RelicModel
	{
		return runState.Players.Any(static player => player.GetRelic<TRune>() != null);
	}

	private static void AddTreasures(RunState runState, ActMap source, AugmentedActMap result)
	{
		int skipThroughOrder = -1;
		if (source is SpoilsActMap)
		{
			// 藏宝图把枚举到的第一个宝箱当成目的地，新宝箱只能排在它后面。
			skipThroughOrder = source.GetAllMapPoints().ToList().FindIndex(static point => point.PointType == MapPointType.Treasure);
			if (skipThroughOrder < 0)
			{
				PackLog.Warn(LogTag, "The spoils map has no treasure node; extra treasure nodes were not added.");
				return;
			}
		}

		result.ConvertNodes(runState, MapPointType.Treasure, ExtraTreasureNodes, RareTreasureKey, skipThroughOrder);
	}
}

/// <summary>敌方「极速追杀」：没有玩家地图海克斯时，也在每幕地图追加一层精英节点。</summary>
internal static class EnemyRapidHuntMapPatch
{
	[HarmonyPatch(typeof(Hook), nameof(Hook.ModifyGeneratedMap))]
	[PackPatch("map.enemy-rapid-hunt.elite-layer", "敌方海克斯：极速追杀")]
	private static class EliteLayerPatch
	{
		[HarmonyPostfix]
		private static void Postfix(IRunState runState, ref ActMap __result)
		{
			if (!EnemyHexState.IsActive<RzdiyHex172EnemyRune>(runState))
			{
				return;
			}

			if (__result is AugmentedActMap augmented)
			{
				if (!augmented.HasApplied("enemy-rapid-hunt"))
				{
					augmented.AppendLayersBeforeBoss(MapPointType.Elite, 1, "enemy-rapid-hunt");
				}

				return;
			}

			if (__result is StandardActMap or SpoilsActMap)
			{
				__result = MapAugmentation.Apply(runState, __result);
			}
		}
	}
}
