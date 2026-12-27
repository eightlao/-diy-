namespace HextechRunesrzdiy220;

/// <summary>「离子聚变」（故障机器人）：每激发一个等离子充能球，本场战斗的能量上限加 1；战斗结束清零，计数显示本场已增加的点数。</summary>
public sealed class RzdiyHex061Rune : PackHexRune
{
	private int _bonusMaxEnergy;

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedBonusMaxEnergy
	{
		get => _bonusMaxEnergy;
		set
		{
			_bonusMaxEnergy = Math.Max(0, value);
			InvokeDisplayAmountChanged();
		}
	}

	public override bool ShowCounter => IsInLiveCombat;

	public override int DisplayAmount => IsCanonical ? 0 : _bonusMaxEnergy;

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return player == Owner ? amount + _bonusMaxEnergy : amount;
	}

	// 本场战斗的能量上限加成：每场战斗开打前 / 结束后清零。
	public override Task BeforeCombatStart()
	{
		SavedBonusMaxEnergy = 0;
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		SavedBonusMaxEnergy = 0;
		return Task.CompletedTask;
	}

	public override Task AfterOrbEvoked(PlayerChoiceContext choiceContext, OrbModel orb, IEnumerable<Creature> targets)
	{
		if (orb is PlasmaOrb && orb.Owner == Owner && Owner.Creature.IsAlive)
		{
			SavedBonusMaxEnergy++;
			Flash();
		}

		return Task.CompletedTask;
	}
}
