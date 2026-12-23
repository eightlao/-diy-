namespace HextechRunesrzdiy180;

// ============================================================================
// 042 弱击（敌方，银色）
// 原文：敌人给予的虚弱翻倍。
// 与 RzdiyHex041Rune 同一钩子：本敌人（Power 持有者）给予的 WeakPower 数值 ×2。
// ============================================================================

public sealed class RzdiyHex042EnemyPower : PowerModel
{
	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override bool IsVisibleInternal => false;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => Array.Empty<IHoverTip>(); // 文本严格对齐 H：不显示额外悬浮提示

	public override decimal ModifyPowerAmountGivenMultiplicative(PowerModel power, Creature giver, decimal amount, Creature target, CardModel cardSource)
	{
		if (power is not WeakPower
			|| giver != Owner
			|| amount <= 0m
			|| target == null
			|| target.Side == Owner.Side)
		{
			return 1m;
		}

		return 2m;
	}
}
