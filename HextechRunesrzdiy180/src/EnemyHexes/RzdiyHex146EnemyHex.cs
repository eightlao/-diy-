using System.Runtime.CompilerServices;

namespace HextechRunesrzdiy180;

/// <summary>敌方「能量汲取」：玩家受到敌人未被格挡的伤害时，该玩家下回合能量减 1，每回合至多触发两次。</summary>
public sealed class RzdiyHex146EnemyPower : EnemyHexPower
{
	private sealed class RoundTriggers
	{
		internal int Round = -1;
		internal int Count;
	}

	// 每个敌人各有一份能力，次数上限由全场共用，所以按战斗记录而不是按能力实例。
	private static readonly ConditionalWeakTable<ICombatState, RoundTriggers> TriggersByCombat = new();

	public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
	{
		if (dealer != Owner
			|| result.UnblockedDamage <= 0
			|| target.Side != CombatSide.Player
			|| target.Player == null
			|| Owner.CombatState is not { } combatState)
		{
			return;
		}

		RoundTriggers triggers = TriggersByCombat.GetOrCreateValue(combatState);
		if (triggers.Round != combatState.RoundNumber)
		{
			triggers.Round = combatState.RoundNumber;
			triggers.Count = 0;
		}

		if (triggers.Count >= Amount)
		{
			return;
		}

		triggers.Count++;
		Flash();
		await PowerCmd.Apply<RzdiyHex146EnergyDrainPower>(choiceContext, target, 1m, Owner, null);
	}
}

/// <summary>「能量汲取」施加给玩家：下次能量重置后减少等同层数的能量，然后移除。</summary>
public sealed class RzdiyHex146EnergyDrainPower : EnemyHexPower
{
	public override async Task AfterEnergyReset(Player player)
	{
		if (player != Owner.Player || Amount <= 0)
		{
			return;
		}

		await PlayerCmd.LoseEnergy(Amount, player);
		await PowerCmd.Remove(this);
	}
}
