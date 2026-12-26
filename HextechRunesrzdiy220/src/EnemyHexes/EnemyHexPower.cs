namespace HextechRunesrzdiy220;

/// <summary>
/// 敌方海克斯施加给敌人的能力。它只承载效果，不在能力栏显示；效果说明由海克斯自己的描述给出，因此也没有悬浮提示。
/// </summary>
public abstract class EnemyHexPower : PowerModel
{
	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override bool IsVisibleInternal => false;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => [];
}
