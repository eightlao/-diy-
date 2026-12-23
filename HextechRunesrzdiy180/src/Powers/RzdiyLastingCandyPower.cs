namespace HextechRunesrzdiy180;

/// <summary>
/// 094 给“吃不完的糖”跨过 2 阈值后挂上的展示型 buff（照 TheHuntPower 的展示 Power 结构）。
/// 实际效果仍由原版 LastingCandy.TryModifyCardRewardOptions 在 CombatRewardsSeen=1（就绪）时发放额外能力牌。
/// 图标由 PackPowerIconHooks 重定向为原版 LastingCandy 遗物图标；PowerModel.Id = RZDIY_LASTING_CANDY_POWER。
/// </summary>
public sealed class RzdiyLastingCandyPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;
}
