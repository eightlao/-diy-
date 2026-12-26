namespace HextechRunesrzdiy220;

/// <summary>「飞镖型护盾」（通用）：打出技能牌时，手牌里每有一张其他技能牌，这张牌多获得 3 点格挡；不给格挡的技能牌在打出后直接获得。</summary>
public sealed class RzdiyHex034Rune : PackHexRune
{
	private const decimal BlockPerOtherSkill = 3m;

	// 正在打出、加成还没有发放的技能牌，值是打出时手牌里其他技能牌的数量。技能牌结算中途可能再打出别的技能牌，所以逐张记。
	private Dictionary<CardModel, int> _pendingOtherSkills = [];

	protected override void AfterCloned()
	{
		base.AfterCloned();
		_pendingOtherSkills = [];
	}

	public override Task BeforeCombatStart()
	{
		_pendingOtherSkills.Clear();
		return Task.CompletedTask;
	}

	public override Task BeforeCardPlayed(CardPlay cardPlay)
	{
		if (cardPlay.Player == Owner && HextechCardEffectTypes.IsSkillForEffects(cardPlay.Card))
		{
			_pendingOtherSkills[cardPlay.Card] = PileType.Hand.GetPile(Owner).Cards
				.Count(card => card != cardPlay.Card && HextechCardEffectTypes.IsSkillForEffects(card));
		}

		return Task.CompletedTask;
	}

	// 流光溢彩先直接查询一次下回合的格挡，再获得当前的格挡；加成已经算进下回合那份，这里不再重复给。
	public override Task BeforeBlockGained(Creature creature, decimal amount, ValueProp props, CardModel? cardSource)
	{
		if (cardSource is Glitterstream)
		{
			_pendingOtherSkills.Remove(cardSource);
		}

		return Task.CompletedTask;
	}

	// 卡面预览时 cardPlay 为 null，不计入加成。
	public override decimal ModifyBlockAdditive(Creature target, decimal block, ValueProp props, CardModel? cardSource, CardPlay? cardPlay)
	{
		return cardPlay != null
			&& cardSource != null
			&& cardSource.Owner == Owner
			&& target == Owner.Creature
				? BlockPerOtherSkill * _pendingOtherSkills.GetValueOrDefault(cardSource)
				: 0m;
	}

	// 一张牌多次获得格挡时，只有第一次有加成。
	public override Task AfterModifyingBlockAmount(decimal modifiedAmount, CardModel? cardSource, CardPlay? cardPlay)
	{
		if (cardSource != null)
		{
			_pendingOtherSkills.Remove(cardSource);
		}

		return Task.CompletedTask;
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (!_pendingOtherSkills.Remove(cardPlay.Card, out int otherSkills)
			|| otherSkills == 0
			|| Owner.Creature.IsDead
			|| CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}

		Flash();
		await CreatureCmd.GainBlock(Owner.Creature, BlockPerOtherSkill * otherSkills, ValueProp.Unpowered, cardPlay);
	}
}
