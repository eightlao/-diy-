namespace HextechRunesrzdiy180;

/// <summary>等离子充能球被激发时，额外增加一点能量上限</summary>
public sealed partial class RzdiyHex061Rune : RzdiyHexBatchRune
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

	protected override bool IsRoleAllowed(Player player) => IsDefectPlayer(player);

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return player == Owner ? amount + _bonusMaxEnergy : amount;
	}

	public override Task AfterOrbEvoked(PlayerChoiceContext choiceContext, OrbModel orb, IEnumerable<Creature> targets)
	{
		if (orb.IsCanonical || orb is not PlasmaOrb || orb.Owner != Owner || Owner.Creature.IsDead)
		{
			return Task.CompletedTask;
		}

		SavedBonusMaxEnergy++;
		Flash();
		return Task.CompletedTask;
	}
}
