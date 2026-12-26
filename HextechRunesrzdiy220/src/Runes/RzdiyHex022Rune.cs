namespace HextechRunesrzdiy220;

/// <summary>「升级：欺凌」（战士）：欺凌额外给予目标造成伤害一半的易伤；拾起时将一张欺凌加入牌组。</summary>
public sealed class RzdiyHex022Rune : PackHexRune
{
	// 易伤以欺凌为来源，如果给予易伤又引出伤害，不再触发一轮。
	private static readonly HextechScopedDepthGuard VulnerableApplyGuard = new();

	protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<Bully>()];

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<Bully>(1);
	}

	public override async Task AfterDamageGiven(
		PlayerChoiceContext choiceContext,
		Creature? dealer,
		DamageResult result,
		ValueProp props,
		Creature target,
		CardModel? cardSource)
	{
		int vulnerable = result.TotalDamage / 2;
		if (VulnerableApplyGuard.IsActive
			|| cardSource is not Bully
			|| cardSource.Owner != Owner
			|| !IsDamageFromOwner(dealer, cardSource)
			|| Owner.Creature.IsDead
			|| target.Side != CombatSide.Enemy
			|| target.IsDead
			|| vulnerable <= 0)
		{
			return;
		}

		await VulnerableApplyGuard.RunAsync(async () =>
		{
			Flash([target]);
			await PowerCmd.Apply<VulnerablePower>(choiceContext, target, vulnerable, Owner.Creature, cardSource);
		});
	}
}
