using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunesrzdiy180;

internal static class RzdiyHexBatch024046Helper
{
	internal static CardModel CreateMaxUpgradedCard<T>(Player owner) where T : CardModel
	{
		CardModel card = owner.RunState.CreateCard<T>(owner);
		UpgradeToMax(card);
		return card;
	}

	// 2026-12-21：战斗中生成牌必须经 CombatState.CreateCard 登记进 CombatState._allCards。
	// RunState.CreateCard 只进 RunState，新牌没有 CombatState 归属；等它加入手牌后 CardModel.CombatState 会
	// 因 Pile 是战斗堆而回退读 Owner.Creature.CombatState，但 CombatState.ContainsCard 仍为 false
	// → 打出时 CardPileCmd.AddDuringManualCardPlay 抛 "must be added to a CombatState before playing it" → 卡留在空中。
	// 幸运方块 040 的 AfterCardGeneratedForCombat 在战斗中生成 地狱之刃/声东击西/白噪声 时走这里。
	internal static CardModel CreateMaxUpgradedCardForCombat<T>(Player owner) where T : CardModel
	{
		CardModel card = owner.Creature.CombatState is { } combatState
			? combatState.CreateCard<T>(owner)
			: owner.RunState.CreateCard<T>(owner);
		UpgradeToMax(card);
		return card;
	}

	internal static void UpgradeToMax(CardModel card)
	{
		for (int i = 0; i < 16 && card.IsUpgradable && card.CurrentUpgradeLevel < card.MaxUpgradeLevel; i++)
		{
			CardCmd.Upgrade(card, CardPreviewStyle.None);
		}
	}
}
