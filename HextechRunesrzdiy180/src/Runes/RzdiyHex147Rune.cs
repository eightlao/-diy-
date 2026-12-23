namespace HextechRunesrzdiy180;

/// <summary>
/// 「冥想」（通用）：回合结束时，如果本回合打出的牌不超过 1 张，每损失 10% 最大生命就获得 1 层再生（至少 1 层，最多 10 层），且下一张攻击牌免费，到下回合结束为止。
/// 拥有再生时受到的伤害减半；你打出攻击牌、在回合中额外抽牌或受到敌人给予的负面效果后失去再生。
/// </summary>
public sealed class RzdiyHex147Rune : PackHexRune
{
	private const int MaxCardsPlayed = 1;
	private const int MinRegen = 1;
	private const int MaxRegen = 10;
	private const decimal RegenDamageMultiplier = 0.5m;

	private bool _nextAttackIsFree;

	public override Task BeforeCombatStart()
	{
		_nextAttackIsFree = false;
		return Task.CompletedTask;
	}

	public override bool TryModifyEnergyCostInCombatLate(CardModel card, decimal originalCost, out decimal modifiedCost)
	{
		bool isFree = _nextAttackIsFree
			&& card.Owner == Owner
			&& card.Type == CardType.Attack
			&& card.Pile?.Type is PileType.Hand or PileType.Play;
		modifiedCost = isFree ? 0m : originalCost;
		return isFree;
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Card.Owner == Owner && cardPlay.Card.Type == CardType.Attack && !Owner.Creature.IsDead)
		{
			_nextAttackIsFree = false;
			await LoseRegen();
		}
	}

	// 回合开始的固定抽牌不算。
	public override async Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
	{
		if (card.Owner == Owner && !fromHandDraw && CombatManager.Instance.IsPartOfPlayerTurn(Owner))
		{
			await LoseRegen();
		}
	}

	public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
	{
		if (amount > 0m
			&& power.Owner == Owner.Creature
			&& applier?.Side == CombatSide.Enemy
			&& power.GetTypeForAmount(amount) == PowerType.Debuff)
		{
			await LoseRegen();
		}
	}

	public override decimal ModifyDamageMultiplicativeCompat(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		return amount > 0m && target == Owner.Creature && target.GetPowerAmount<RegenPower>() > 0 ? RegenDamageMultiplier : 1m;
	}

	public override async Task AfterTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		Creature creature = Owner.Creature;
		if (side != creature.Side
			|| creature.IsDead
			|| CombatManager.Instance.IsOverOrEnding
			|| creature.CombatState is not { } combatState)
		{
			return;
		}

		_nextAttackIsFree = false;
		int cardsPlayed = CombatManager.Instance.History.CardPlaysStarted
			.Count(entry => entry.HappenedThisTurn(combatState) && entry.CardPlay.Player == Owner);
		if (cardsPlayed > MaxCardsPlayed)
		{
			return;
		}

		int regen = Math.Clamp((creature.MaxHp - creature.CurrentHp) * 10 / creature.MaxHp, MinRegen, MaxRegen);
		Flash();
		await PowerCmd.Apply<RegenPower>(choiceContext, creature, regen, creature, null);
		_nextAttackIsFree = true;
	}

	private async Task LoseRegen()
	{
		if (!Owner.Creature.IsDead)
		{
			await PowerCmd.Remove<RegenPower>(Owner.Creature);
		}
	}
}
