namespace HextechRunesrzdiy180;

/// <summary>每回合当你首次造成未被格挡的伤害时，对目标打出一张狂宴</summary>
public sealed partial class RzdiyHex107Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Feed>()
	];
	private bool _triggeredThisTurn;

	protected override bool IsRoleAllowed(Player player) => IsIroncladPlayer(player);

	public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
	{
		if (Owner.Creature.IsDead
			|| target.Side != CombatSide.Enemy
			|| target.IsDead
			|| result.UnblockedDamage <= 0
			|| !IsDamageFromOwner(dealer, cardSource)
			|| Owner.Creature.CombatState is not { } combatState)
		{
			return;
		}

		EnsureTurnScopedStateCurrent(() => _triggeredThisTurn = false);
		if (_triggeredThisTurn)
		{
			return;
		}

		_triggeredThisTurn = true;
		UpdateTurnScopedStateIdentity();
		Flash([target]);
		CardModel feed = combatState.CreateCard<Feed>(Owner);
		await CardCmd.AutoPlay(choiceContext, feed, target);
	}
}
