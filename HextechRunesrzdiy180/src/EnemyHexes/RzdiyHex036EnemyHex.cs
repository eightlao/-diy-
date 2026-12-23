using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunesrzdiy180;

/// <summary>敌方「偏差认知」：选定时把每名玩家最近获得的 1/2/3 张牌变化为带固有的偏差认知。第一幕不出现。</summary>
/// <remarks>变化在 <see cref="StageCompletionPatch"/> 里只做一次；能力本身只负责战斗中恢复固有。</remarks>
public sealed class RzdiyHex036EnemyPower : EnemyHexPower
{
	public override Task AfterCardEnteredCombat(CardModel card)
	{
		if (card is { Owner: not null, DeckVersion: { } deckVersion }
			&& HextechRunesApi.IsPersistentInnateTracked(deckVersion)
			&& !card.Keywords.Contains(CardKeyword.Innate))
		{
			HextechRunesApi.RestorePersistentInnate(card);
		}

		return Task.CompletedTask;
	}

	/// <summary>本幕新出现、之前几幕没有时才变化；沿用到后面几幕时不再重复。</summary>
	/// <returns>是否改动了牌组。</returns>
	internal static async Task<bool> TransformOnAcquisitionAsync(RunState runState, object modifier, int actIndex)
	{
		if (EnemyHexState.FindKind<RzdiyHex035Rune>() is not { } kind
			|| !HextechInternals.GetEnemyHexesForAct(modifier, actIndex).Contains(kind)
			|| HextechInternals.GetEnemyHexesBeforeAct(modifier, actIndex).Contains(kind))
		{
			return false;
		}

		bool changed = false;
		int count = EnemyHexRules.TierValue(runState, 1, 2, 3);
		foreach (Player player in runState.Players)
		{
			if (!player.Creature.IsDead)
			{
				changed |= await TransformLatestCardsAsync(player, count);
			}
		}

		return changed;
	}

	private static async Task<bool> TransformLatestCardsAsync(Player player, int count)
	{
		// 牌组按获得顺序追加，末尾的就是最近获得的。
		List<CardTransformation> transformations = player.Deck.Cards
			.Where(static card => card.IsTransformable && card is not BiasedCognition)
			.TakeLast(count)
			.Select(card => CardTransformUpgradeHelper.CreateFixedReplacementTransformation(card, player.RunState.CreateCard<BiasedCognition>(player)))
			.ToList();
		if (transformations.Count == 0)
		{
			return false;
		}

		foreach (CardPileAddResult result in await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout))
		{
			if (result.cardAdded is { } transformed)
			{
				HextechRunesApi.TrackPersistentInnate(transformed);
				CardCmd.ApplyKeyword(transformed, CardKeyword.Innate);
			}
		}

		return true;
	}
}
