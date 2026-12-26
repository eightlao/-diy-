namespace HextechRunesrzdiy220;

/// <summary>「真言」：达到 10 层时消耗 10 层，获得能量并进入神格。移植自《杀戮尖塔》观者的 Mantra。</summary>
public sealed class RzdiyMantraPower : PowerModel
{
	private const int DivinityThreshold = 10;
	private const int DivinityEnergy = 3;

	private bool _enteringDivinity;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
	{
		if (power != this
			|| _enteringDivinity
			|| Amount < DivinityThreshold
			|| Owner.IsDead
			|| Owner.Player is not { } player)
		{
			return;
		}

		_enteringDivinity = true;
		try
		{
			await PowerCmd.ModifyAmount(this, -DivinityThreshold, player.Creature, null);
			await PlayerCmd.GainEnergy(DivinityEnergy, player);
			await PowerCmd.Apply<RzdiyDivinityPower>(choiceContext, player.Creature, 1m, player.Creature, null);
		}
		finally
		{
			_enteringDivinity = false;
		}

		RzdiyDivinityFeedback.PlayEnter(player);
	}
}
