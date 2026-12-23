namespace HextechRunesrzdiy180;

/// <summary>「斋戒」：每回合开始时少获得能量。</summary>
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
