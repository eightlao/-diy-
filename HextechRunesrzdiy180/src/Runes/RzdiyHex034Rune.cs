namespace HextechRunesrzdiy180;

/// <summary>打出技能牌时，你手上每额外有一张技能牌，这张牌多获得3点格挡</summary>
public sealed partial class RzdiyHex034Rune : RzdiyHexBatchRune
{
	private const decimal BlockPerOtherSkill = 3m;
	private int _otherSkillsAtPlay;
	private bool _blockModifiedThisPlay;

	protected override bool IsRoleAllowed(Player player) => true;

	// 在打出前快照“手上除这张牌外的技能牌数量”。
	public override Task BeforeCardPlayed(CardPlay cardPlay)
	{
		if (cardPlay.Player == Owner && HextechCardEffectTypes.IsSkillForEffects(cardPlay.Card))
		{
			_otherSkillsAtPlay = PileType.Hand.GetPile(Owner).Cards.Count(
				card => !ReferenceEquals(card, cardPlay.Card) && HextechCardEffectTypes.IsSkillForEffects(card));
			_blockModifiedThisPlay = false;
		}

		return Task.CompletedTask;
	}

	// “这张牌多获得3点格挡”：走原版格挡数值管线，为本次技能牌获得的格挡加上 3 × 其它手牌技能数。
	public override decimal ModifyBlockAdditive(Creature target, decimal block, ValueProp props, CardModel? cardSource, CardPlay? cardPlay)
	{
		if (cardPlay == null
			|| cardSource == null
			|| cardSource.Owner != Owner
			|| !ReferenceEquals(cardPlay.Card, cardSource)
			|| target != Owner.Creature
			|| !HextechCardEffectTypes.IsSkillForEffects(cardSource)
			|| _otherSkillsAtPlay <= 0
			|| _blockModifiedThisPlay)
		{
			return 0m;
		}

		_blockModifiedThisPlay = true;
		return BlockPerOtherSkill * _otherSkillsAtPlay;
	}

	// 兜底：有些技能牌本身不走格挡数值管线（不产生格挡）；此时这张牌按“3 × 其它手牌技能数”获得格挡。
	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Player != Owner || !HextechCardEffectTypes.IsSkillForEffects(cardPlay.Card))
		{
			return;
		}

		int otherSkills = _otherSkillsAtPlay;
		bool blockAlreadyModified = _blockModifiedThisPlay;
		_otherSkillsAtPlay = 0;
		_blockModifiedThisPlay = false;
		if (otherSkills <= 0
			|| blockAlreadyModified
			|| Owner.Creature.IsDead
			|| Owner.Creature.CombatState == null
			|| CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}

		Flash();
		await CreatureCmd.GainBlock(Owner.Creature, BlockPerOtherSkill * otherSkills, ValueProp.Unpowered, cardPlay);
	}
}
