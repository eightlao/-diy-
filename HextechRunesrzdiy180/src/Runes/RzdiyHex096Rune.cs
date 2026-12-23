using MegaCrit.Sts2.Core.CardSelection;

namespace HextechRunesrzdiy180;

/// <summary>每当你有卡牌被删除时，可以额外选择一张牌删除；额外效果不会触发本效果。</summary>
public sealed partial class RzdiyHex096Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	private bool _selectingExtraRemoval;
	private static List<CardModel>? _pendingRemovalBatch;
	private static bool _promptingExtraRemoval;

	// 「每当你有卡牌被删除时」：原版所有删牌统一走 CardPileCmd.RemoveFromDeck → Hook.BeforeCardRemoved。
	// 2026-12-20 修复：Cook(选2张后逐张删)/融合者(选2张后批量删) 这类「先选多张，再逐张 RemoveFromDeck」流程，
	// 不能在每张 BeforeCardRemoved 里立刻弹额外删牌：外层其余待删牌还在 deck 中且马上会被删，
	// 选它会在外层第二次删除时抛空引用（Cook 异常后可反复点=火堆无限），融合者也会变成每删1张额外删1张（多删一张）。
	// 现在由 FromDeckForRemoval 的返回记录本批待删牌：前几张被删时只消数，等最后一张将删时才弹一次。
	public override async Task BeforeCardRemoved(CardModel card)
	{
		if (_selectingExtraRemoval || card.Owner != Owner || Owner.Creature.IsDead)
		{
			return;
		}

		if (_pendingRemovalBatch != null)
		{
			int index = _pendingRemovalBatch.FindIndex(candidate => ReferenceEquals(candidate, card));
			if (index >= 0)
			{
				_pendingRemovalBatch.RemoveAt(index);
				if (_pendingRemovalBatch.Count > 0)
				{
					return;
				}

				_pendingRemovalBatch = null;
			}
		}

		_selectingExtraRemoval = true;
		_promptingExtraRemoval = true;
		try
		{
			CardSelectorPrefs prefs = new(CardSelectorPrefs.RemoveSelectionPrompt, 1)
			{
				Cancelable = true,
				RequireManualConfirmation = true
			};
			List<CardModel> selected = (await CardSelectCmd.FromDeckForRemoval(Owner, prefs, candidate => candidate != card)).ToList();
			_promptingExtraRemoval = false;
			if (selected.Count == 0)
			{
				return;
			}

			Flash();
			foreach (CardModel extra in selected)
			{
				await CardPileCmd.RemoveFromDeck(extra);
			}
		}
		finally
		{
			_promptingExtraRemoval = false;
			_selectingExtraRemoval = false;
		}
	}

	// 记录「先选后删」的待删牌批次，供 BeforeCardRemoved 判断当前是不是最后一张。
	[HarmonyPatch(typeof(CardSelectCmd), nameof(CardSelectCmd.FromDeckForRemoval))]
	private static class BatchRemovalSelectionPatch
	{
		[HarmonyPostfix]
		private static void Postfix(ref Task<IEnumerable<CardModel>> __result)
		{
			__result = RecordAsync(__result);
		}

		private static async Task<IEnumerable<CardModel>> RecordAsync(Task<IEnumerable<CardModel>> original)
		{
			IEnumerable<CardModel> selected = await original;
			if (!_promptingExtraRemoval)
			{
				List<CardModel> list = selected.ToList();
				_pendingRemovalBatch = list.Count > 0 ? list : null;
			}

			return selected;
		}
	}
}
