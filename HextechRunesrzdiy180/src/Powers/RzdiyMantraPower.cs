namespace HextechRunesrzdiy180;

/// <summary>
/// 009「真言」：STS1 观者 Mantra。达到 10 层时消耗 10 层（溢出保留）并进入神格：获得 3 点能量，本回合攻击三倍伤害。
/// </summary>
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
			|| Owner.Player == null)
		{
			return;
		}

		_enteringDivinity = true;
		try
		{
			// STS1：达到 10 层时立刻消耗恰好 10 层真言（溢出保留），获得 3 点能量并进入神格。
			await PowerCmd.ModifyAmount(this, -DivinityThreshold, Owner, null);
			await PlayerCmd.GainEnergy(DivinityEnergy, Owner.Player);
			await PowerCmd.Apply<RzdiyDivinityPower>(choiceContext, Owner, 1m, Owner, null);
			// STS1 观者 DivinityStance.onEnterStance：原版 enter/loop 音效 + BorderFlash(粉) + 20 枚放射粒子 + 眼/光晕粒子。
			RzdiyDivinityFeedback.PlayEnter(Owner.Player);
		}
		finally
		{
			_enteringDivinity = false;
		}
	}
}
