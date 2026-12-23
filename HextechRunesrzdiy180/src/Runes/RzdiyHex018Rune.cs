namespace HextechRunesrzdiy180;

/// <summary>每回合你打出的第一张耗能 2 点或以上的攻击牌，会被连续打出两次，将死灵诅咒加入你的牌组（死灵诅咒是塔一诅咒，查询相关数值与效果和卡图并一比一复刻，括号内容不显示）</summary>
public sealed partial class RzdiyHex018Rune : RzdiyHexBatchRune
{
	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<RzdiyNecronomicurseCard>()
	];

	private bool _triggeredThisTurn;

	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<RzdiyNecronomicurseCard>(1);
	}

	public override Task BeforeCombatStart()
	{
		_triggeredThisTurn = false;
		UpdateTurnScopedStateIdentity();
		return Task.CompletedTask;
	}

	private void ResetTurnScopedTrigger() => _triggeredThisTurn = false;

	// 与官方「每回合第一张」重放类符文同口径：EnsureTurnScopedStateCurrent 按持有者
	// 的回合号（含额外回合）懒清零；ModifyCardPlayCount 可能被预测轮询多次，只读；
	// 真正消费标记放在 AfterModifyingCardPlayCount（每次真实出牌只触发一次）。
	public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount)
	{
		EnsureTurnScopedStateCurrent(ResetTurnScopedTrigger);
		if (_triggeredThisTurn || !IsOwnedAttack(card) || !IsOwnedCardWithEffectiveCostAtLeast(card, 2m))
		{
			return playCount;
		}

		return playCount + 1;
	}

	public override Task AfterModifyingCardPlayCount(CardModel card)
	{
		EnsureTurnScopedStateCurrent(ResetTurnScopedTrigger);
		if (IsOwnedAttack(card) && IsOwnedCardWithEffectiveCostAtLeast(card, 2m) && TryConsumeTurnProc(ref _triggeredThisTurn))
		{
			Flash();
		}

		return Task.CompletedTask;
	}
}
