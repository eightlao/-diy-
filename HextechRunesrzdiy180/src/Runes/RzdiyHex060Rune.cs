namespace HextechRunesrzdiy180;

/// <summary>「核心充能」（故障机器人）：每当你激发一个充能球，随机获得 3 点临时力量或 3 点临时敏捷。</summary>
public sealed class RzdiyHex060Rune : PackHexRune
{
	private int _evokeOrdinal;

	public override Task BeforeCombatStart()
	{
		_evokeOrdinal = 0;
		return Task.CompletedTask;
	}

	public override async Task AfterOrbEvoked(PlayerChoiceContext choiceContext, OrbModel orb, IEnumerable<Creature> targets)
	{
		if (Owner.Creature.IsDead || orb.IsCanonical || orb.Owner != Owner)
		{
			return;
		}

		int ordinal = _evokeOrdinal++;
		RunState runState = (RunState)Owner.RunState;
		bool strength = HextechStableRandom.Index(
			runState,
			2,
			"rdiy-hex060",
			HextechStableRandom.PlayerKey(Owner),
			(Owner.Creature.CombatState?.RoundNumber ?? 0).ToString(),
			ordinal.ToString(),
			orb.Id.Entry) == 1;

		Flash();
		if (strength)
		{
			await PowerCmd.Apply<RzdiyHex060TemporaryStrengthPower>(choiceContext, Owner.Creature, 3m, Owner.Creature, null);
		}
		else
		{
			await PowerCmd.Apply<RzdiyHex060TemporaryDexterityPower>(choiceContext, Owner.Creature, 3m, Owner.Creature, null);
		}
	}
}
