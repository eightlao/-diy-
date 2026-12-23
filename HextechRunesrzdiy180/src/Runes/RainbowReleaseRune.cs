namespace HextechRunesrzdiy180;

/// <summary>「彩虹释放」（故障机器人）：你受到未被格挡的伤害时，依次生成闪电、冰霜、黑暗充能球各一个。</summary>
public sealed class RainbowReleaseRune : PackHexRune
{
	public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		if (target != Owner.Creature
			|| Owner.Creature.IsDead
			|| result.UnblockedDamage <= 0
			|| !CombatManager.Instance.IsInProgress)
		{
			return;
		}

		Flash();
		await OrbCmd.Channel<LightningOrb>(choiceContext, Owner);
		await OrbCmd.Channel<FrostOrb>(choiceContext, Owner);
		await OrbCmd.Channel<DarkOrb>(choiceContext, Owner);
	}
}
