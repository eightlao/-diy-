using MegaCrit.Sts2.Core.Map;

namespace HextechRunesrzdiy220;

/// <summary>「会员卡」的地图：在首领前加一行，只有一个特殊商店。它可能套在 <see cref="AugmentedActMap"/> 外面。</summary>
internal sealed class ExtraShopActMap : CopiedActMap
{
	private readonly AugmentedActMap? _augmented;

	private ExtraShopActMap(ActMap source)
		: base(source)
	{
		_augmented = source as AugmentedActMap;
	}

	/// <summary>套在里面的地图是否已经做过该项改动。</summary>
	internal bool HasApplied(string key) => _augmented?.HasApplied(key) == true;

	/// <summary>
	/// 返回加了特殊商店的副本；没有能通往首领的末行节点时返回 null。
	/// 通往首领的每条路线都多一个商店可选，不去商店也能直达首领。
	/// </summary>
	internal static ExtraShopActMap? TryCreate(ActMap source, AbstractModel shopQuest, out MapPoint? shop)
	{
		shop = null;
		if (source.GetRowCount() <= 1)
		{
			return null;
		}

		ExtraShopActMap map = new(source);
		List<MapPoint> parents = map.GetLastRow().Where(point => point.Children.Contains(map.BossMapPoint)).ToList();
		if (parents.Count == 0)
		{
			return null;
		}

		int row = map.AddRowsBeforeBoss(1);
		shop = map.AddFixedPoint(parents[parents.Count / 2].coord.col, row, MapPointType.Shop);
		foreach (MapPoint parent in parents)
		{
			parent.AddChildPoint(shop);
		}

		shop.AddChildPoint(map.BossMapPoint);
		shop.AddQuest(shopQuest);
		return map;
	}
}
