using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunesrzdiy180;

/// <summary>寰宇之王（储君，棱彩）：你的职业牌可以变成其他职业的牌；回合结束时，变化你的所有手牌并升级，然后将其全部打出。</summary>
public sealed partial class RzdiyHex021Rune : RzdiyHexBatchRune
{
	private bool _resolvingEndTurn;

	protected override bool IsRoleAllowed(Player player) => IsRegentPlayer(player);

	public override async Task BeforeTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (_resolvingEndTurn
			|| side != Owner.Creature.Side
			|| Owner.Creature.IsDead
			|| Owner.Creature.CombatState is not HextechCombatState combatState
			|| CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}

		_resolvingEndTurn = true;
		try
		{
			List<CardModel> hand = PileType.Hand.GetPile(Owner).Cards.ToList();
			List<CardTransformation> transformations = [];
			for (int i = 0; i < hand.Count; i++)
			{
				CardModel original = hand[i];
				if (!CardTransformUpgradeHelper.CanTransformToRandomCardInCombatPiles(original))
				{
					continue;
				}

				try
				{
					IEnumerable<CardModel> options = GetTransformationOptionsForEndTurn(original);
					transformations.Add(CardTransformUpgradeHelper.CreateStableOptionTransformation(
						original,
						options,
						(RunState)Owner.RunState,
						"rdiy-021-transform",
						i));
				}
				catch (Exception ex)
				{
					PackLog.Warn("Rzdiy021", $"Skipping transform for {original.Id.Entry}: {ex.GetType().Name}: {ex.Message}");
				}
			}

			if (transformations.Count > 0)
			{
				Flash();
				await CardCmd.Transform(transformations, null);
			}

			List<CardModel> handAfterTransform = PileType.Hand.GetPile(Owner).Cards.ToList();
			foreach (CardModel card in handAfterTransform)
			{
				if (card.IsUpgradable)
				{
					CardCmd.Upgrade(card, CardPreviewStyle.None);
				}
			}

			for (int i = 0; i < handAfterTransform.Count; i++)
			{
				if (CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
				{
					break;
				}

				CardModel card = handAfterTransform[i];
				if (card.Pile?.Type != PileType.Hand)
				{
					continue;
				}

				Creature? target = RzdiyHexBatch001_023_Helper.PickAutoPlayTarget(
					Owner,
					card,
					"rdiy-021-autoplay-target",
					combatState.RoundNumber.ToString(),
					i.ToString());
				await CardCmd.AutoPlay(choiceContext, card, target);
			}
		}
		catch (Exception ex)
		{
			PackLog.Warn("Rzdiy021", $"End-turn transform/autoplay failed: {ex.GetType().Name}: {ex.Message}");
		}
		finally
		{
			_resolvingEndTurn = false;
		}
	}

	// 只在本符文自己的「回合结束时变化手牌」中使用全职业候选池，不修改 CardFactory 全局候选（避免影响其它卡牌的变化效果）。
	private IEnumerable<CardModel> GetTransformationOptionsForEndTurn(CardModel original)
	{
		if (!IsCharacterCard(original))
		{
			return CardFactory.GetDefaultTransformationOptions(original, true);
		}

		// 「你的职业牌可以变成其他职业的牌」：职业牌的变化候选取所有角色池，按原版变化过滤条件筛选。
		IEnumerable<CardModel> candidates = ModelDb.AllCharacters
			.SelectMany(character => character.CardPool.GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint));
		if (original.Rarity is not (CardRarity.Status or CardRarity.Curse))
		{
			candidates = candidates.Where(static card => card.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare);
		}

		candidates = candidates.Where(static card => card.CanBeGeneratedInCombat);
		candidates = candidates.Where(card => card.Id != original.Id && card.IsAllowedInRun(Owner.RunState));
		return candidates.DistinctBy(static card => card.Id);
	}

	private static bool IsCharacterCard(CardModel card)
	{
		return card.Pool is { } pool && ModelDb.AllCharacters.Any(character => character.CardPool == pool);
	}
}
