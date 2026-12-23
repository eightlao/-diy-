using MegaCrit.Sts2.Core.CardSelection;

namespace HextechRunesrzdiy180;

/// <summary>「安东尼的怨恨」（通用）：每当你的牌被移除时，可以额外选择 1 张牌移除；额外移除的牌不再触发。</summary>
public sealed class RzdiyHex096Rune : PackHexRune
{
	// 选牌移除时，选中但还没移除的牌。每次克隆都换新列表，否则多名持有者会共用同一份。
	private List<CardModel> _pendingRemovals = [];

	// 正在一次性移除的整批牌，不一定经过选牌界面。稍后还会移除，不能再作为额外移除的候选。
	private IReadOnlyList<CardModel> _removalBatch = [];
	private bool _removingExtra;

	protected override void AfterCloned()
	{
		base.AfterCloned();
		_pendingRemovals = [];
	}

	// 一次选多张的移除要等最后一张才询问：其余待移除的牌还在牌组里，选中其中一张会在稍后被移除第二次而抛异常。
	public override async Task BeforeCardRemoved(CardModel card)
	{
		if (_removingExtra
			|| card.Owner != Owner
			|| Owner.Creature.IsDead
			|| (_pendingRemovals.Remove(card) && _pendingRemovals.Count > 0))
		{
			return;
		}

		_removingExtra = true;
		try
		{
			CardSelectorPrefs prefs = new(CardSelectorPrefs.RemoveSelectionPrompt, 1)
			{
				Cancelable = true,
				RequireManualConfirmation = true
			};
			foreach (CardModel extra in (await CardSelectCmd.FromDeckForRemoval(Owner, prefs, candidate => candidate != card && !_removalBatch.Contains(candidate))).ToList())
			{
				Flash();
				await CardPileCmd.RemoveFromDeck(extra);
			}
		}
		finally
		{
			_removingExtra = false;
		}
	}

	private async Task<IEnumerable<CardModel>> TrackSelectionAsync(Task<IEnumerable<CardModel>> selection)
	{
		List<CardModel> selected = (await selection).ToList();
		_pendingRemovals = [.. selected];
		return selected;
	}

	/// <remarks>移除的 Hook 只逐张通知，不知道同一批还剩几张，只能从选牌结果里得到。</remarks>
	[HarmonyPatch(typeof(CardSelectCmd), nameof(CardSelectCmd.FromDeckForRemoval))]
	[PackPatch("rune.rzdiy-096.selected-removals", "安东尼的怨恨", Hexes = [typeof(RzdiyHex096Rune)])]
	private static class RemovalSelectionPatch
	{
		[HarmonyPostfix]
		private static void Postfix(Player player, ref Task<IEnumerable<CardModel>> __result)
		{
			if (player.GetRelic<RzdiyHex096Rune>() is { _removingExtra: false } rune)
			{
				__result = rune.TrackSelectionAsync(__result);
			}
		}
	}

	/// <remarks>选中同一批里还没轮到的牌，原版轮到它时会因为它已不在牌组里而抛异常。</remarks>
	[HarmonyPatch(typeof(CardPileCmd), nameof(CardPileCmd.RemoveFromDeck), typeof(IReadOnlyList<CardModel>), typeof(bool))]
	[PackPatch("rune.rzdiy-096.removal-batch", "安东尼的怨恨", Hexes = [typeof(RzdiyHex096Rune)])]
	private static class RemovalBatchPatch
	{
		[HarmonyPrefix]
		private static void Prefix(IReadOnlyList<CardModel> cards)
		{
			if (cards.Count > 1 && cards[0].Owner?.GetRelic<RzdiyHex096Rune>() is { } rune)
			{
				rune._removalBatch = cards;
			}
		}
	}
}
