using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Saves;

namespace HextechRunesrzdiy180;

/// <summary>选择任意张卡，将其变化为两张同样的随机同稀有度卡</summary>
public sealed partial class RzdiyHex011Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		List<CardModel> candidates = Owner.Deck.Cards
			.Where(static card => card.IsTransformable && HasSameRarityTargets(card))
			.ToList();
		if (candidates.Count == 0)
		{
			return;
		}

		IEnumerable<CardModel> selected = await CardSelectCmd.FromDeckGeneric(
			Owner,
			new CardSelectorPrefs(CardSelectorPrefs.TransformSelectionPrompt, 0, candidates.Count)
			{
				Cancelable = true,
				RequireManualConfirmation = true
			},
			candidate => candidates.Contains(candidate));

		List<CardTransformation> transformations = [];
		foreach (CardModel card in selected)
		{
			List<CardModel> options = GetSameRarityTargets(card);
			if (options.Count == 0)
			{
				continue;
			}

			// 同稀有度随机一张（稳定随机，各端一致）；用显式 CardTransformation，兼容 Basic 等
			// CreateStableOptionTransformation 内部只允许 Common/Uncommon/Rare 的过滤。
			CardModel canonicalReplacement = HextechStableRandom.Pick(
				options,
				(RunState)Owner.RunState,
				HextechStableRandom.CardKey,
				"rzdiy-011-fission",
				HextechStableRandom.PlayerKey(Owner),
				transformations.Count.ToString(),
				HextechStableRandom.CardKey(card));
			CardModel replacement = Owner.RunState.CreateCard(canonicalReplacement, Owner);
			CardTransformUpgradeHelper.PreserveUpgradeLevel(card, replacement);
			transformations.Add(new CardTransformation(card, replacement));
		}

		if (transformations.Count == 0)
		{
			return;
		}

		Flash();
		IEnumerable<CardPileAddResult> results = await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout);
		foreach (CardPileAddResult result in results.Where(static result => result.success).ToList())
		{
			CardModel replacement = result.cardAdded;
			if (replacement == null)
			{
				continue;
			}

			// 「两张同样的」：变化得到第一张后，再给同一张卡各加一份相同升级等级的复制品。
			CardModel copy = Owner.RunState.CreateCard(replacement.CanonicalInstance, Owner);
			CardTransformUpgradeHelper.PreserveUpgradeLevel(replacement, copy);
			SaveManager.Instance.MarkCardAsSeen(copy);
			await CardPileCmd.Add(copy, PileType.Deck);
		}
	}

	// 「随机同稀有度卡」= 该玩家可用的角色卡池 + 无色池里同稀有度的所有候选（排除原牌本身）。
	private static List<CardModel> GetSameRarityTargets(CardModel card)
	{
		Player owner = card.Owner;
		IEnumerable<CardModel> pool = owner.Character.CardPool
			.GetUnlockedCards(owner.UnlockState, owner.RunState.CardMultiplayerConstraint)
			.Concat(ModelDb.CardPool<ColorlessCardPool>()
				.GetUnlockedCards(owner.UnlockState, owner.RunState.CardMultiplayerConstraint));
		return pool
			.Where(candidate => candidate.Rarity == card.Rarity && candidate.Id != card.Id)
			.Distinct()
			.OrderBy(HextechStableRandom.CardKey, StringComparer.Ordinal)
			.ToList();
	}

	private static bool HasSameRarityTargets(CardModel card)
	{
		return GetSameRarityTargets(card).Count > 0;
	}
}
