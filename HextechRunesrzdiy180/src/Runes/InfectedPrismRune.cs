namespace HextechRunesrzdiy180;

/// <summary>感染棱柱（通用，黄金，仅联机）：队友每打出一张技能牌，你获得 3 点活力。</summary>
public sealed class InfectedPrismRune : HextechRelicBase
{
	private const decimal VigorPerSkill = 3m;


	public override bool IsAvailableForPlayer(Player player)
	{
		return IsNetworkMultiplayer();
	}

	// 2026-12-22 round126：
	// - 「队友」用 NetId + 阵营双重判定（玩家引用偶发由网络还原对象不同时也不会漏/误触）；
	// - 只认同一玩家阵营的另一名玩家打出的技能牌（不把敌人卡/自己当队友）；
	// - 施加活力使用独立的 BlockingPlayerChoiceContext，不再复用别人的出牌 context；
	// - 显式 Info 日志（owner/caster/card），方便联机实测确认触发。
	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		Player? caster = cardPlay.Player;
		if (caster == null
			|| ReferenceEquals(caster, Owner)
			|| caster.NetId == Owner.NetId
			|| caster.Creature == null
			|| caster.Creature.Side != Owner.Creature?.Side
			|| !HextechCardEffectTypes.IsSkillForEffects(cardPlay.Card)
			|| Owner.Creature.IsDead
			|| Owner.Creature.CombatState == null
			|| CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}

		PackLog.Info("InfectedPrism", $"trigger: owner={Owner.NetId} caster={caster.NetId} card={cardPlay.Card.Id.Entry}");
		Flash();
		await PowerCmd.Apply<VigorPower>(new BlockingPlayerChoiceContext(), Owner.Creature, VigorPerSkill, Owner.Creature, cardPlay.Card);
	}

	// 兼容旧调用的纯判定（单测/审计可复用）：该 CardPlay 是否为另一名同阵营玩家打出的技能牌。
	internal bool IsTeammateSkillPlay(CardPlay cardPlay)
	{
		Player? caster = cardPlay.Player;
		return caster != null
			&& !ReferenceEquals(caster, Owner)
			&& caster.NetId != Owner.NetId
			&& caster.Creature != null
			&& Owner.Creature != null
			&& caster.Creature.Side == Owner.Creature.Side
			&& HextechCardEffectTypes.IsSkillForEffects(cardPlay.Card);
	}

}
