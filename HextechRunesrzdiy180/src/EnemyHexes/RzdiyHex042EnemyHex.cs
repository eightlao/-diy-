namespace HextechRunesrzdiy180;

/// <summary>敌方「弱击」：敌人给予玩家的虚弱翻倍。</summary>
public sealed class RzdiyHex042EnemyPower : EnemyHexPower
{
	public override decimal ModifyPowerAmountGivenMultiplicative(PowerModel power, Creature giver, decimal amount, Creature? target, CardModel? cardSource)
	{
		return power is WeakPower && giver == Owner && amount > 0m && target != null && target.Side != Owner.Side ? 2m : 1m;
	}
}
