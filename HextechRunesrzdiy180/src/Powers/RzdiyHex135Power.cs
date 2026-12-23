namespace HextechRunesrzdiy180;

/// <summary>
/// 斋戒的能量惩罚：每回合开始时（AfterEnergyReset，能量已重置后）少获得 1 点能量；多层时按层数扣减。
/// 对应塔一 Fasting「Gain 1 less Energy at the start of each turn」。
/// </summary>
public sealed class RzdiyHex135Power : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override async Task AfterEnergyReset(Player player)
	{
		if (player == Owner.Player)
		{
			await PlayerCmd.LoseEnergy(Amount, player);
		}
	}
}
