namespace HextechRunesrzdiy180;

/// <summary>「虚弱戳击」（猎人）：用小刀对带有虚弱的敌人造成伤害时，将一张小刀加入手牌；每回合最多触发 2 次。</summary>
public sealed class RzdiyHex106Rune : PackHexRune
{
	private const int MaxTriggersPerTurn = 2;

	private int _triggersThisTurn;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Shiv>()
	];

	public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
	{
		if (cardSource is not Shiv
			|| result.TotalDamage <= 0
			|| target.Side != CombatSide.Enemy
			|| target.IsDead
			|| target.GetPowerAmount<WeakPower>() <= 0
			|| Owner.Creature.IsDead
			|| !IsDamageFromOwner(dealer, cardSource)
			|| Owner.Creature.CombatState is not { } combatState)
		{
			return;
		}

		EnsureTurnScopedStateCurrent(() => _triggersThisTurn = 0);
		if (TryConsumeTurnProc(ref _triggersThisTurn, MaxTriggersPerTurn))
		{
			Flash([target]);
			await Shiv.CreateInHand(Owner, combatState, Owner);
		}
	}
}
