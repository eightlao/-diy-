using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Hooks;

namespace HextechRunesrzdiy180;

// ============================================================================

// 095 安东尼的怨恨（敌方，金色）
// 原文：你删牌会失去4/8/12生命。
// 原版「删牌」= CardPileCmd.RemoveFromDeck → Hook.BeforeCardRemoved。
// 在该钩子后缀里：当前幕 1/2/3 → 该玩家失去 4/8/12 点生命（SetCurrentHp，可致死）。
// ============================================================================

[HarmonyPatch(typeof(Hook), nameof(Hook.BeforeCardRemoved), typeof(IRunState), typeof(CardModel))]
internal static class RzdiyHex095Hook
{
	[HarmonyPostfix]
	private static void Postfix(IRunState runState, CardModel card)
	{
		if (!PackEnemyHexState.IsActive(runState, typeof(RzdiyHex096Rune)) || card?.Owner is not { } owner)
		{
			return;
		}

		Creature creature = owner.Creature;
		if (creature.IsDead)
		{
			return;
		}

		int loss = RzdiyEnemyHexShared.TierValue(runState, 4, 8, 12);
		int hp = Math.Max(0, creature.CurrentHp - loss);
		if (hp == creature.CurrentHp)
		{
			return;
		}

		TaskHelper.RunSafely(CreatureCmd.SetCurrentHp(creature, hp));
	}
}

/// <summary>095 的占位 Power（实际效果在 RzdiyHex095Hook）。</summary>
public sealed class RzdiyHex095EnemyPower : PowerModel
{
	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override bool IsVisibleInternal => false;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => Array.Empty<IHoverTip>(); // 文本严格对齐 H：不显示额外悬浮提示
}
