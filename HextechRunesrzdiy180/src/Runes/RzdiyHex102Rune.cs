namespace HextechRunesrzdiy180;

/// <summary>回合开始时，往手牌加入一张粘液，回合开始时额外获得一点能量</summary>
public sealed partial class RzdiyHex102Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Slimed>()
	];
	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new EnergyVar(1)
	];

	protected override bool IsRoleAllowed(Player player) => IsDefectPlayer(player);

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return player == Owner ? amount + DynamicVars.Energy.BaseValue : amount;
	}

	public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, HextechCombatState combatState)
	{
		if (player != Owner || Owner.Creature.IsDead)
		{
			return;
		}

		CardModel slimed = combatState.CreateCard<Slimed>(Owner);
		await HextechCardGeneration.AddGeneratedCardToCombat(slimed, PileType.Hand, addedByPlayer: true);
	}
}
