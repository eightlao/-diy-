namespace HextechRunesrzdiy220;

/// <summary>「巨噬」（战士）：每回合第一次对敌人造成未被格挡的伤害时，对其打出一张狂宴。</summary>
public sealed class RzdiyHex107Rune : PackHexRune
{
	private bool _triggeredThisTurn;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Feed>()
	];

	public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
	{
		if (result.UnblockedDamage <= 0
			|| target.Side != CombatSide.Enemy
			|| target.IsDead
			|| Owner.Creature.IsDead
			|| !IsDamageFromOwner(dealer, cardSource))
		{
			return;
		}

		EnsureTurnScopedStateCurrent(() => _triggeredThisTurn = false);
		if (TryConsumeTurnProc(ref _triggeredThisTurn))
		{
			Flash([target]);
			await AutoPlay.PlayGeneratedAsync<Feed>(Owner, choiceContext, target);
		}
	}
}
