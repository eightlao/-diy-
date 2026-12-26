using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunesrzdiy220;

/// <summary>生成已升到满级的牌。</summary>
internal static class UpgradedCards
{
	/// <summary>加入牌组用的牌。</summary>
	internal static CardModel CreateForDeck<TCard>(Player owner) where TCard : CardModel
	{
		return UpgradeToMax(owner.RunState.CreateCard<TCard>(owner));
	}

	/// <summary>加入战斗牌堆用的牌；不在战斗中时与 <see cref="CreateForDeck{TCard}"/> 相同。</summary>
	/// <remarks>战斗里的牌必须由战斗状态创建，否则打出时原版会拒绝，牌停在半空。</remarks>
	internal static CardModel CreateForCombat<TCard>(Player owner) where TCard : CardModel
	{
		return owner.Creature.CombatState is { } combatState
			? UpgradeToMax(combatState.CreateCard<TCard>(owner))
			: CreateForDeck<TCard>(owner);
	}

	internal static CardModel UpgradeToMax(CardModel card)
	{
		while (card.IsUpgradable && card.CurrentUpgradeLevel < card.MaxUpgradeLevel)
		{
			int level = card.CurrentUpgradeLevel;
			CardCmd.Upgrade(card, CardPreviewStyle.None);
			if (card.CurrentUpgradeLevel == level)
			{
				// 被其他模组拦下的升级不会改变等级，不能一直重试。
				break;
			}
		}

		return card;
	}
}
