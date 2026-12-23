namespace HextechRunesrzdiy180;

/// <summary>使用药水后50%立刻生成一瓶药水</summary>
public sealed partial class RzdiyHex123Rune : RzdiyHexBatchRune
{
	private const int PotionChancePercent = 50;
	private int _potionUses;

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedRzdiy123PotionUses
	{
		get => _potionUses;
		set => _potionUses = Math.Max(0, value);
	}

	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task AfterPotionUsed(PotionModel potion, Creature? target)
	{
		if (potion.Owner != Owner || Owner.Creature.IsDead || !Owner.HasOpenPotionSlots)
		{
			return;
		}

		int ordinal = _potionUses;
		_potionUses++;
		RunState runState = (RunState)Owner.RunState;
		if (!HextechStableRandom.PercentChance(runState, PotionChancePercent, "rzdiy-123-potion", HextechStableRandom.PlayerKey(Owner), ordinal.ToString()))
		{
			return;
		}

		bool inCombat = Owner.Creature.CombatState != null && CombatManager.Instance.IsInProgress;
		List<PotionModel> pool = PotionFactory.GetPotionOptions(Owner)
			.Where(p => !inCombat || p.CanBeGeneratedInCombat)
			.ToList();
		if (pool.Count == 0)
		{
			return;
		}

		PotionModel picked = HextechStableRandom.Pick(
			pool,
			runState,
			HextechStableRandom.PotionKey,
			"rzdiy-123-roll",
			HextechStableRandom.PlayerKey(Owner),
			ordinal.ToString());
		Flash();
		await PotionCmd.TryToProcure(picked.ToMutable(), Owner);
	}
}
