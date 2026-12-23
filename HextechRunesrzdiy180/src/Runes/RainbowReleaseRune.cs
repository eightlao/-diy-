namespace HextechRunesrzdiy180;

/// <summary>彩虹释放（故障机器人，黄金）：受到未被格挡的伤害时，依次生成闪电、冰霜、暗黑充能球。</summary>
public sealed class RainbowReleaseRune : HextechRelicBase
{
	public override bool IsAvailableForPlayer(Player player)
	{
		return IsDefectPlayer(player);
	}

	public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		if (target != Owner.Creature
			|| Owner.Creature.IsDead
			|| result.UnblockedDamage <= 0
			|| !CombatManager.Instance.IsInProgress
			|| Owner.Creature.CombatState == null)
		{
			return;
		}

		Flash([Owner.Creature]);
		await OrbCmd.Channel<LightningOrb>(choiceContext, Owner);
		await OrbCmd.Channel<FrostOrb>(choiceContext, Owner);
		await OrbCmd.Channel<DarkOrb>(choiceContext, Owner);
	}
}
