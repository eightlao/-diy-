namespace HextechRunesrzdiy220;

/// <summary>「感染棱柱」（通用，联机）：队友每打出一张技能牌，你获得 3 点活力。</summary>
public sealed class InfectedPrismRune : PackHexRune, IMultiplayerOnlyHex
{
	private const decimal VigorPerSkill = 3m;

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Player == Owner
			|| !HextechCardEffectTypes.IsSkillForEffects(cardPlay.Card)
			|| Owner.Creature.IsDead
			|| CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}

		// 不沿用队友出牌的选择上下文，由此引出的选择不属于那名队友。
		Flash();
		await PowerCmd.Apply<VigorPower>(new BlockingPlayerChoiceContext(), Owner.Creature, VigorPerSkill, Owner.Creature, cardPlay.Card);
	}
}
