namespace HextechRunesrzdiy180;

/// <summary>「死灵之书」（通用）：每回合打出的第一张耗能 2 点或以上的攻击牌会额外打出一次；拾起时将一张死灵诅咒加入牌组。</summary>
public sealed class RzdiyHex018Rune : PackHexRune
{
	private const decimal MinimumCost = 2m;
	private const int NotTriggered = -1;

	// 已经触发过的回合，按持有者自己的回合号记，额外回合也算新的一回合。
	private int _triggeredTurn = NotTriggered;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<RzdiyNecronomicurseCard>()];

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<RzdiyNecronomicurseCard>(1);
	}

	public override Task BeforeCombatStart()
	{
		_triggeredTurn = NotTriggered;
		return Task.CompletedTask;
	}

	public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount)
	{
		return IsOwnedAttack(card)
			&& IsOwnedCardWithEffectiveCostAtLeast(card, MinimumCost)
			&& Owner.PlayerCombatState?.TurnNumber != _triggeredTurn
				? playCount + 1
				: playCount;
	}

	public override Task AfterModifyingCardPlayCount(CardModel card)
	{
		_triggeredTurn = Owner.PlayerCombatState?.TurnNumber ?? NotTriggered;
		Flash();
		return Task.CompletedTask;
	}
}
