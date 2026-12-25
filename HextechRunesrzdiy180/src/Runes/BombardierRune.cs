namespace HextechRunesrzdiy180;

/// <summary>「炸弹人」（通用）：回合开始时获得 1 层炸弹（3 回合后对所有敌人造成 40 点伤害），并获得 1 张带虚无的「炸弹」牌。</summary>
public sealed class BombardierRune : PackHexRune
{
	private int _lastBombTurn = -1;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DynamicVar("TurnsPerBomb", 3m),
		new DamageVar(40m, ValueProp.Unpowered)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<TheBomb>()];

	public override Task BeforeCombatStart()
	{
		_lastBombTurn = -1;
		return Task.CompletedTask;
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		// 同一回合只给一次。额外回合的 RoundNumber 不变，要按玩家自己的回合数判断。
		if (player != Owner
			|| Owner.Creature.IsDead
			|| Owner.PlayerCombatState is not { TurnNumber: var turn }
			|| turn == _lastBombTurn
			|| Owner.Creature.CombatState is not { } combatState)
		{
			return;
		}

		_lastBombTurn = turn;
		Flash();
		if (await PowerCmd.Apply<TheBombPower>(choiceContext, Owner.Creature, DynamicVars["TurnsPerBomb"].BaseValue, Owner.Creature, null) is { } bomb)
		{
			bomb.SetDamage(DynamicVars.Damage.BaseValue);
		}

		// 一张带虚无的「炸弹」牌：不打出就在回合结束时消耗，打出则再获得一层炸弹。
		CardModel bombCard = combatState.CreateCard<TheBomb>(Owner);
		bombCard.AddKeyword(CardKeyword.Ethereal);
		await HextechCardGeneration.AddGeneratedCardToCombat(bombCard, PileType.Hand, addedByPlayer: true);
	}
}
