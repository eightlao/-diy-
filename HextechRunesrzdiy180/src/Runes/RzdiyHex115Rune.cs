using MegaCrit.Sts2.Core.Map;

namespace HextechRunesrzdiy180;

/// <summary>「会员卡」（通用）：每幕地图在首领前多一个特殊商店，里面只卖商店遗物。</summary>
/// <remarks>
/// 特殊商店用任务标记认出。标记不随存档保存，所以把坐标存在遗物上，读档后按坐标重新标记。
/// 商店货架的处理在 <c>RzdiyHex115Rune.Shop.cs</c>。
/// </remarks>
public sealed partial class RzdiyHex115Rune : PackHexRune
{
	private const string LogTag = "MemberCard";

	// 三项初始值都是 -1，而第一幕、第一列是 0：必须同时保存 0 与 -1。
	// 不能用 SaveIfNotPropertyDefault：取属性默认值会 new 一个遗物，ModelDb 同 ID 重复注册会抛 DuplicateModelException 黑屏。
	// 不用按初值判断的话，第一幕读档后认不出已有的商店，会再追加一个，原来的商店也变回普通商店。
	[SavedProperty(SerializationCondition.AlwaysSave)]
	public int SavedShopAct { get; set; } = -1;

	[SavedProperty(SerializationCondition.AlwaysSave)]
	public int SavedShopCol { get; set; } = -1;

	[SavedProperty(SerializationCondition.AlwaysSave)]
	public int SavedShopRow { get; set; } = -1;

	internal static bool IsOwnedByAnyPlayer(IRunState runState)
	{
		return runState.Players.Any(static player => player.GetRelic<RzdiyHex115Rune>() != null);
	}

	/// <summary>任何时候拿到都在当前地图上补出特殊商店，不必等到下一幕。</summary>
	public override async Task AfterObtained()
	{
		RunState runState = (RunState)Owner.RunState;
		if (!CanAddShop(runState.Map)
			|| runState.Map.GetAllMapPoints().Any(static point => point.Quests.Any(static quest => quest is RzdiyHex115Rune))
			|| ExtraShopActMap.TryCreate(runState.Map, this, out MapPoint? shop) is not { } map)
		{
			return;
		}

		runState.Map = map;
		RecordShop(runState, runState.CurrentActIndex, shop!.coord);
		RunManager.Instance.InvokeMapChanged(clearDrawings: false);
		await PackSave.SaveRunAsync(runState);
	}

	public override ActMap ModifyGeneratedMapLate(IRunState runState, ActMap map, int actIndex)
	{
		if (!CanAddShop(map))
		{
			return map;
		}

		if (FindSavedShop(runState, map, actIndex) is { } saved)
		{
			// 读档得到的地图已经包含这个商店，只需重新标记。
			RecordShop(runState, actIndex, saved.coord);
			return map;
		}

		if (ExtraShopActMap.TryCreate(map, this, out MapPoint? shop) is not { } result)
		{
			return map;
		}

		RecordShop(runState, actIndex, shop!.coord);
		return result;
	}

	public override Task AfterMapGenerated(ActMap map, int actIndex)
	{
		MapPoint? shop = GetSavedShop(map, actIndex);
		foreach (MapPoint point in map.GetAllMapPoints().Where(point => point != shop))
		{
			foreach (RzdiyHex115Rune stale in point.Quests.OfType<RzdiyHex115Rune>().ToArray())
			{
				point.RemoveQuest(stale);
			}
		}

		if (shop != null && !shop.Quests.Contains(this))
		{
			shop.AddQuest(this);
		}

		return Task.CompletedTask;
	}

	private static bool CanAddShop(ActMap map)
	{
		return map is StandardActMap or AugmentedActMap or SpoilsActMap or SavedActMap;
	}

	/// <summary>坐标写给全部持有者：多人持有时每个人的遗物都能单独恢复标记。</summary>
	private static void RecordShop(IRunState runState, int actIndex, MapCoord coord)
	{
		foreach (RzdiyHex115Rune rune in GetOwnedRunes(runState))
		{
			rune.SavedShopAct = actIndex;
			rune.SavedShopCol = coord.col;
			rune.SavedShopRow = coord.row;
		}
	}

	private static MapPoint? FindSavedShop(IRunState runState, ActMap map, int actIndex)
	{
		return GetOwnedRunes(runState)
			.Select(rune => rune.GetSavedShop(map, actIndex))
			.FirstOrDefault(static shop => shop != null);
	}

	private MapPoint? GetSavedShop(ActMap map, int actIndex)
	{
		return SavedShopAct == actIndex
			&& SavedShopCol >= 0
			&& SavedShopRow >= 0
			&& map.GetPoint(SavedShopCol, SavedShopRow) is { PointType: MapPointType.Shop } shop
				? shop
				: null;
	}

	private static IEnumerable<RzdiyHex115Rune> GetOwnedRunes(IRunState runState)
	{
		return runState.Players.Select(static player => player.GetRelic<RzdiyHex115Rune>()).OfType<RzdiyHex115Rune>();
	}
}
