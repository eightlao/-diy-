namespace HextechRunesrzdiy180;

/// <summary>当你用小刀攻击到带虚弱的敌人，生成一张小刀，每回合最多触发两次</summary>
public sealed partial class RzdiyHex106Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Shiv>()
	];
	private int _triggersThisTurn;

	protected override bool IsRoleAllowed(Player player) => IsSilentPlayer(player);

	public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
	{
		if (Owner.Creature.IsDead
			|| target.Side != CombatSide.Enemy
			|| target.IsDead
			|| result.TotalDamage <= 0
			|| cardSource is not Shiv
			|| !IsDamageFromOwner(dealer, cardSource)
			|| target.GetPowerAmount<WeakPower>() <= 0)
		{
			return;
		}

		if (Owner.Creature.CombatState is not { } combatState)
		{
			return;
		}

		EnsureTurnScopedStateCurrent(() => _triggersThisTurn = 0);
		if (!TryConsumeTurnProc(ref _triggersThisTurn, 2))
		{
			return;
		}

		Flash([target]);
		await Shiv.CreateInHand(Owner, combatState, Owner);
	}
}
