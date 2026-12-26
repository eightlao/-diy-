namespace HextechRunesrzdiy220;

/// <summary>「再来一杯」（通用）：你使用药水后，有 50% 的概率获得一瓶随机药水。</summary>
public sealed class RzdiyHex123Rune : PackHexRune
{
	private const int PotionChancePercent = 50;

	private int _potionUses;

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedRzdiy123PotionUses
	{
		get => _potionUses;
		set => _potionUses = Math.Max(0, value);
	}

	public override async Task AfterPotionUsed(PotionModel potion, Creature? target)
	{
		if (potion.Owner != Owner || Owner.Creature.IsDead || !Owner.HasOpenPotionSlots)
		{
			return;
		}

		RunState runState = (RunState)Owner.RunState;
		string playerKey = HextechStableRandom.PlayerKey(Owner);
		string ordinal = _potionUses.ToString();
		_potionUses++;
		if (!HextechStableRandom.PercentChance(runState, PotionChancePercent, "rzdiy-123-potion", playerKey, ordinal))
		{
			return;
		}

		bool inCombat = Owner.Creature.CombatState != null && CombatManager.Instance.IsInProgress;
		List<PotionModel> pool = PotionFactory.GetPotionOptions(Owner)
			.Where(option => !inCombat || option.CanBeGeneratedInCombat)
			.ToList();
		if (pool.Count == 0)
		{
			return;
		}

		PotionModel picked = HextechStableRandom.Pick(pool, runState, HextechStableRandom.PotionKey, "rzdiy-123-roll", playerKey, ordinal);
		Flash();
		await PotionCmd.TryToProcure(picked.ToMutable(), Owner);
	}
}
