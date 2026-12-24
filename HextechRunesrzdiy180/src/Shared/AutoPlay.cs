using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunesrzdiy180;

/// <summary>由海克斯替玩家打出牌时共用的步骤。</summary>
internal static class AutoPlay
{
	/// <summary>生成一张只在本场战斗存在的牌并打出。不在战斗中或玩家已死亡时不做任何事。</summary>
	internal static async Task PlayGeneratedAsync<TCard>(
		Player owner,
		PlayerChoiceContext choiceContext,
		Creature? target = null,
		bool upgraded = false,
		bool exhaust = false)
		where TCard : CardModel
	{
		if (owner.Creature.IsDead || owner.Creature.CombatState is not { } combatState)
		{
			return;
		}

		CardModel card = combatState.CreateCard<TCard>(owner);
		if (upgraded)
		{
			CardCmd.Upgrade(card, CardPreviewStyle.None);
		}

		if (exhaust)
		{
			card.ExhaustOnNextPlay = true;
		}

		await CardCmd.AutoPlay(choiceContext, card, target);
	}

	/// <summary>为需要指定目标的牌随机选目标；不需要目标或没有可选目标时返回 null。</summary>
	internal static Creature? PickTarget(Player owner, CardModel card, params string?[] saltParts)
	{
		if (owner.Creature.CombatState is not { } combatState)
		{
			return null;
		}

		List<Creature> candidates = card.TargetType switch
		{
			TargetType.AnyEnemy => combatState.HittableEnemies.Where(static enemy => enemy.IsAlive).ToList(),
			TargetType.AnyPlayer => combatState.Players.Select(static player => player.Creature).Where(static creature => creature.IsAlive).ToList(),
			TargetType.AnyAlly => GetOtherAlivePlayers(owner).Select(static player => player.Creature).ToList(),
			_ => []
		};
		return candidates.Count == 0
			? null
			: HextechStableRandom.Pick(candidates, (RunState)owner.RunState, static creature => creature.CombatId?.ToString() ?? "", saltParts);
	}

	internal static List<Player> GetOtherAlivePlayers(Player owner)
	{
		return owner.RunState.Players
			.Where(player => player != owner && player.Creature is { IsAlive: true })
			.OrderBy(static player => player.NetId)
			.ToList();
	}
}
