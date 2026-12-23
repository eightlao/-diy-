using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunesrzdiy180;

/// <summary>「寰宇之王」（储君）：自己的回合结束时，随机变化所有手牌并升级，然后全部打出；其中的职业牌可以变化成任意职业的牌。</summary>
public sealed class RzdiyHex021Rune : PackHexRune
{
	public override async Task BeforeTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side != Owner.Creature.Side
			|| Owner.Creature.IsDead
			|| Owner.Creature.CombatState is not { } combatState
			|| CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}

		await TransformHandAsync();

		List<CardModel> hand = GetHand();
		foreach (CardModel card in hand.Where(static card => card.IsUpgradable))
		{
			CardCmd.Upgrade(card, CardPreviewStyle.None);
		}

		for (int i = 0; i < hand.Count; i++)
		{
			if (CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
			{
				return;
			}

			// 前面打出的牌可能已经把后面的牌弃掉或消耗。
			CardModel card = hand[i];
			if (card.Pile?.Type != PileType.Hand)
			{
				continue;
			}

			Creature? target = AutoPlay.PickTarget(
				Owner,
				card,
				"rdiy-021-autoplay-target",
				combatState.RoundNumber.ToString(),
				i.ToString());
			await CardCmd.AutoPlay(choiceContext, card, target);
		}
	}

	private async Task TransformHandAsync()
	{
		List<CardModel> hand = GetHand();
		List<CardTransformation> transformations = [];
		for (int i = 0; i < hand.Count; i++)
		{
			if (CardTransformUpgradeHelper.CanTransformToRandomCardInCombatPiles(hand[i]))
			{
				transformations.Add(CardTransformUpgradeHelper.CreateStableOptionTransformation(
					hand[i],
					GetTransformationOptions(hand[i]),
					(RunState)Owner.RunState,
					"rdiy-021-transform",
					i));
			}
		}

		if (transformations.Count > 0)
		{
			Flash();
			await CardCmd.Transform(transformations, null);
		}
	}

	private List<CardModel> GetHand() => PileType.Hand.GetPile(Owner).Cards.ToList();

	// 职业牌的候选扩大到所有职业；稀有度、能否在战斗中生成等条件由 CreateStableOptionTransformation 统一过滤。
	private IEnumerable<CardModel> GetTransformationOptions(CardModel original)
	{
		if (ModelDb.AllCharacters.All(character => character.CardPool != original.Pool))
		{
			return CardFactory.GetDefaultTransformationOptions(original, isInCombat: true);
		}

		return ModelDb.AllCharacters
			.SelectMany(character => character.CardPool.GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint))
			.Where(card => card.IsAllowedInRun(Owner.RunState))
			.DistinctBy(static card => card.Id);
	}
}
