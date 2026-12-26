namespace HextechRunesrzdiy220;

/// <summary>「史莱姆核心」（故障机器人）：每回合额外获得 1 点能量；回合开始时，将一张黏液加入手牌。</summary>
public sealed class RzdiyHex102Rune : PackHexRune
{
	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new EnergyVar(1)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Slimed>()
	];

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return player == Owner ? amount + DynamicVars.Energy.BaseValue : amount;
	}

	public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, HextechCombatState combatState)
	{
		if (player == Owner && Owner.Creature.IsAlive)
		{
			await HextechCardGeneration.AddGeneratedCardToCombat(combatState.CreateCard<Slimed>(Owner), PileType.Hand, addedByPlayer: true);
		}
	}
}
