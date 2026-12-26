namespace HextechRunesrzdiy220;

/// <summary>「离子聚变」（故障机器人）：每激发一个等离子充能球，能量上限永久加 1，计数显示已增加的点数。</summary>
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

	public override bool ShowCounter => true;

	public override int DisplayAmount => IsCanonical ? 0 : _bonusMaxEnergy;

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return player == Owner ? amount + _bonusMaxEnergy : amount;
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
