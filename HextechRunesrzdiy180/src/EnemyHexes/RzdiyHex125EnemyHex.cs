using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Hooks;

namespace HextechRunesrzdiy180;

/// <summary>敌方海克斯「痛苦永存」的展示遗物（实际效果在 RzdiyHex125EnemyPower 与 125 钩子）。</summary>
public sealed class RzdiyHex125EnemyRune : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Starter;

	public override string PackedIconPath => RzdiyEnemyHexShared.MainRelicImages + "forgottenSoulRune.png";

	protected override string PackedIconOutlinePath => PackedIconPath;

	protected override string BigIconPath => PackedIconPath;
}

// ============================================================================
// 125 痛苦永存（敌方，棱彩）
// 原文：你的诅咒和状态牌无法消耗（类似死灵诅咒无论如何消耗都会回手），诅咒牌获得永恒。
// 2026-12-22 round130：按 StS1 蓝蜡烛×死灵诅咒的交互重做——不再静默拦截/取消消耗，也不删「消耗」关键词；
// 让消耗真实发生（进消耗堆 + 历史 + 全部 AfterCardExhausted 效果：暗影拥抱/无痛/130 重打等照常触发），
// 之后把被 125 保护的状态/诅咒牌回手（Hook.AfterCardExhausted Postfix 等所有消耗时钩子跑完再补回）。
// 死灵诅咒自己的 AfterCardExhausted 仍可在更早的钩子里回手；若它被 130 等先重打/移到弃牌堆，
// 我们自己的处理器也会在 Pile!=Exhaust 时继续回手（见 RzdiyNecronomicurseCard）。
// ② 牌组里的诅咒牌获得「永恒」（CardKeyword.Eternal，不能从牌组移除或变化）。
// ============================================================================

public sealed class RzdiyHex125EnemyPower : PowerModel
{
	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override bool IsVisibleInternal => false;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => Array.Empty<IHoverTip>(); // 文本严格对齐 H：不显示额外悬浮提示

}

internal static class RzdiyHex125ExhaustHook
{
	internal static bool IsProtected(CardModel card)
	{
		if (card.Owner == null || card.Type is not (CardType.Status or CardType.Curse))
		{
			return false;
		}

		ICombatState? combatState = card.Owner.Creature.CombatState;
		return combatState != null && PackEnemyHexState.IsActive(combatState.RunState, typeof(RzdiyHex125EnemyRune));
	}
}

// 2026-12-22 round130：125 的「回手」从 CardCmd.Exhaust Prefix（静默取消消耗）改为正常消耗后的回收入手。
// Hook.AfterCardExhausted 是整组消耗时效果的最后一步：此时其它效果（含 130 的重打）都可能改了牌堆位置；
// 只要受保护牌还没回到手牌，就补一次 CardPileCmd.Add(Hand)。Necronomicurse 自己的 AfterCardExhausted
// 已经回手时此处 Pile==Hand 会跳过，不会重复添加。
[HarmonyPatch(typeof(Hook), nameof(Hook.AfterCardExhausted), typeof(ICombatState), typeof(PlayerChoiceContext), typeof(CardModel), typeof(bool))]
internal static class RzdiyHex125ExhaustReturnPatch
{
	[HarmonyPostfix]
	private static void Postfix(CardModel card, ref Task __result)
	{
		if (!RzdiyHex125ExhaustHook.IsProtected(card))
		{
			return;
		}

		__result = ReturnToHandAfterExhaustAsync(__result, card);
	}

	private static async Task ReturnToHandAfterExhaustAsync(Task original, CardModel card)
	{
		await original;
		if (!RzdiyHex125ExhaustHook.IsProtected(card) || card.Pile == null || card.Pile.Type == PileType.Hand)
		{
			return;
		}

		PackLog.Info("RzdiyHex125", $"exhaust-triggered return to hand: {card.Id.Entry} from {card.Pile.Type}");
		await CardPileCmd.Add(card, PileType.Hand);
	}
}
