namespace HextechRunesrzdiy180;

/// <summary>178. 冥想：在你的回合结束时，若你本回合打出的牌不超过1张，获得再生（已损生命每满10%最大生命+1层，至少1层至多10层）。拥有再生时受伤-50%，下回合第一张攻击牌费用为0；打出攻击牌、回合内额外抽牌或受到敌方负面效果后移除再生。</summary>
public sealed partial class RzdiyHex147Rune : RzdiyHexBatchRune
{
	private const decimal RegenDamageMultiplier = 0.5m;
	private const int MaxRegenStacks = 10;
	private bool _freeAttackPending;

	protected override bool IsRoleAllowed(Player player) => true;

	public override Task BeforeCombatStart()
	{
		_freeAttackPending = false;
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_freeAttackPending = false;
		return Task.CompletedTask;
	}

	public override async Task AfterTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side != Owner.Creature.Side || Owner.Creature.IsDead)
		{
			return;
		}

		HextechCombatState? combatState = Owner.Creature.CombatState;
		if (combatState == null || CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}

		// 上一回合挂起的“第一张攻击牌免费”在本回合结束仍未用掉则作废，再按本回合出牌数重新判定。
		_freeAttackPending = false;
		int cardsPlayed = CombatManager.Instance.History.CardPlaysStarted
			.Count(entry => entry.HappenedThisTurn(combatState) && entry.CardPlay.Player == Owner);
		if (cardsPlayed > 1)
		{
			return;
		}

		int missingHp = Math.Max(0, Owner.Creature.MaxHp - Owner.Creature.CurrentHp);
		// 按已损失生命给层数：每损失 10% 最大生命 +1 层，至少 1 层、最多 10 层（当前生命越低越多）。
		int regen = Math.Clamp(
			missingHp > 0 ? missingHp * 10 / Math.Max(1, Owner.Creature.MaxHp) : 0,
			1,
			MaxRegenStacks);
		Flash();
		await PowerCmd.Apply<RegenPower>(choiceContext, Owner.Creature, regen, Owner.Creature, null);
		_freeAttackPending = true;
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Card.Owner != Owner || Owner.Creature.IsDead)
		{
			return;
		}

		if (cardPlay.Card.Type != CardType.Attack)
		{
			return;
		}

		_freeAttackPending = false;
		await RemoveRegenIfPresent();
	}

	public override async Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
	{
		// 起手抽牌(fromHandDraw)是回合开始的固定摸牌，不属于“回合内抽牌”；只有回合内额外抽牌才移除再生。
		if (card.Owner != Owner
			|| fromHandDraw
			|| Owner.Creature.IsDead
			|| !CombatManager.Instance.IsPartOfPlayerTurn(Owner))
		{
			return;
		}

		await RemoveRegenIfPresent();
	}

	public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
	{
		if (Owner.Creature.IsDead
			|| amount <= 0m
			|| power.Owner != Owner.Creature
			|| applier is not { Side: CombatSide.Enemy }
			|| power.GetTypeForAmount(amount) != PowerType.Debuff)
		{
			return;
		}

		await RemoveRegenIfPresent();
	}

	public override bool TryModifyEnergyCostInCombatLate(CardModel card, decimal originalCost, out decimal modifiedCost)
	{
		modifiedCost = originalCost;
		if (!_freeAttackPending
			|| card.Owner != Owner
			|| card.Type != CardType.Attack
			|| card.Pile?.Type is not (PileType.Hand or PileType.Play))
		{
			return false;
		}

		modifiedCost = 0m;
		return true;
	}

	public override decimal ModifyDamageMultiplicativeCompat(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		if (amount <= 0m || target != Owner.Creature)
		{
			return 1m;
		}

		return Owner.Creature.GetPowerAmount<RegenPower>() > 0 ? RegenDamageMultiplier : 1m;
	}

	private async Task RemoveRegenIfPresent()
	{
		if (Owner.Creature.IsDead || Owner.Creature.GetPowerAmount<RegenPower>() <= 0)
		{
			return;
		}

		await PowerCmd.Remove<RegenPower>(Owner.Creature);
	}
}
