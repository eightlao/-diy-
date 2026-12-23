using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunesrzdiy180;

/// <summary>本批次（001–023）内部共用的私有小工具，不对外暴露。</summary>
internal static class RzdiyHexBatch001_023_Helper
{
	internal static List<Player> OtherAlivePlayers(Player owner)
	{
		return owner.RunState.Players
			.Where(player => player != owner && player.Creature != null && player.Creature.IsAlive)
			.OrderBy(static player => player.NetId)
			.ToList();
	}

	internal static async Task<CardModel?> CreateAndAutoPlay<T>(
		Player owner,
		PlayerChoiceContext choiceContext,
		Creature? target = null,
		bool upgraded = false,
		bool exhaustAfterPlay = false)
		where T : CardModel
	{
		if (owner.Creature.IsDead || owner.Creature.CombatState is not HextechCombatState combatState)
		{
			return null;
		}

		CardModel card = combatState.CreateCard<T>(owner);
		if (upgraded)
		{
			CardCmd.Upgrade(card, CardPreviewStyle.None);
		}

		if (exhaustAfterPlay)
		{
			card.ExhaustOnNextPlay = true;
		}

		await CardCmd.AutoPlay(choiceContext, card, target);
		return card;
	}

	internal static Creature? PickAutoPlayTarget(Player owner, CardModel card, params string?[] saltParts)
	{
		if (owner.Creature.CombatState is not HextechCombatState combatState)
		{
			return null;
		}

		RunState runState = (RunState)owner.RunState;
		if (card.TargetType == TargetType.AnyEnemy)
		{
			List<Creature> enemies = combatState.HittableEnemies.Where(static enemy => enemy.IsAlive).ToList();
			if (enemies.Count == 0)
			{
				return null;
			}

			return HextechStableRandom.Pick(enemies, runState, static enemy => enemy.CombatId?.ToString() ?? "", saltParts);
		}

		if (card.TargetType is TargetType.AnyAlly or TargetType.AnyPlayer)
		{
			List<Creature> candidates = combatState.Players
				.Where(player => player.Creature != null && player.Creature.IsAlive && (card.TargetType == TargetType.AnyPlayer || player != owner))
				.OrderBy(static player => player.NetId)
				.Select(static player => player.Creature)
				.ToList();
			if (candidates.Count == 0)
			{
				return null;
			}

			return HextechStableRandom.Pick(candidates, runState, static creature => creature.CombatId?.ToString() ?? "", saltParts);
		}

		return null;
	}
}
