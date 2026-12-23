namespace HextechRunesrzdiy180;

/// <summary>你的欺凌会额外给予目标敌人造成伤害值一半的易伤层数，拾起时将一张欺凌加入牌组</summary>
public sealed partial class RzdiyHex022Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Bully>()
	];
	// AsyncLocal 重入闸：防止本次施加的易伤本身再次触发 AfterDamageGiven；并发事件不互相抑制。
	private static readonly HextechScopedDepthGuard VulnerableApplyGuard = new();

	protected override bool IsRoleAllowed(Player player) => IsIroncladPlayer(player);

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
		if (VulnerableApplyGuard.IsActive
			|| Owner.Creature.IsDead
			|| target.Side != CombatSide.Enemy
			|| cardSource is not Bully
			|| cardSource.Owner != Owner
			|| !IsDamageFromOwner(dealer, cardSource))
		{
			return;
		}

		int vulnerable = result.TotalDamage / 2;
		if (vulnerable <= 0 || !target.IsAlive)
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
