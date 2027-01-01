using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunesrzdiy220;

/// <summary>
/// 「创造与匕首」（猎人、储君）：猎人移除自己的毒体系，改为能获得储君的无色牌和海克斯；储君移除自己的辉星体系，改为能获得猎人的小刀牌和海克斯。
/// </summary>
public sealed class RzdiyHex068Rune : PackHexRune
{
	protected override bool IsSelectable(Player player) => IsRegentPlayer(player) || IsSilentPlayer(player);

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		RzdiyHex068Archetype removed = RzdiyHex068Rules.GetExchange(Owner).Removed;
		List<CardModel> cards = Owner.Deck.Cards.Where(removed.Includes).ToList();
		List<RelicModel> relics = Owner.Relics.Where(relic => relic != this && removed.Includes(relic)).ToList();
		List<PotionModel> potions = Owner.Potions.Where(removed.Includes).ToList();
		if (cards.Count == 0 && relics.Count == 0 && potions.Count == 0)
		{
			return;
		}

		Flash();
		foreach (CardModel card in cards)
		{
			await CardPileCmd.RemoveFromDeck(card, showPreview: false);
		}

		foreach (RelicModel relic in relics)
		{
			await RelicCmd.Remove(relic);
		}

		foreach (PotionModel potion in potions)
		{
			await PotionCmd.Discard(potion);
		}
	}

	public override CardCreationOptions ModifyCardRewardCreationOptions(Player player, CardCreationOptions options)
	{
		if (player != Owner || WillEnemyPandorasBoxReplacePools(options))
		{
			return options;
		}

		CardPoolModel gainedPool = player.Character is Silent ? ModelDb.CardPool<RegentCardPool>() : ModelDb.CardPool<SilentCardPool>();
		if (options.CardPools.Contains(gainedPool))
		{
			return options;
		}

		(RzdiyHex068Archetype removed, RzdiyHex068Archetype gained) = RzdiyHex068Rules.GetExchange(player);
		HashSet<CardPoolModel> originalPools = options.CardPools.ToHashSet();
		Func<CardModel, bool>? originalFilter = options.CardPoolFilter;
		options.WithCardPools(options.CardPools.Concat([gainedPool]).ToList());
		options.WithFilter(card => gained.Includes(card)
			|| (originalPools.Contains(card.Pool) && !removed.Includes(card) && originalFilter?.Invoke(card) != false));
		return options;
	}

	public override IEnumerable<CardModel> ModifyMerchantCardPool(Player player, IEnumerable<CardModel> options)
	{
		if (player != Owner)
		{
			return options;
		}

		(RzdiyHex068Archetype removed, RzdiyHex068Archetype gained) = RzdiyHex068Rules.GetExchange(player);
		return options
			.Where(card => !removed.Includes(card))
			.Concat(ModelDb.AllCards.Where(gained.Includes))
			.DistinctBy(static card => card.Id)
			.ToList();
	}

	/// <summary>
	/// 敌方「潘多拉魔盒」随后会把战斗奖励的牌池换成其他角色的牌池。先加上流派过滤会让换过的池只剩寥寥几张，
	/// 甚至给不出奖励，因此由它处理（换过的池已包含对方流派的牌）。条件与本体的该敌方海克斯一致。
	/// </summary>
	private bool WillEnemyPandorasBoxReplacePools(CardCreationOptions options)
	{
		return options.Source == CardCreationSource.Encounter
			&& !options.Flags.HasFlag(CardCreationFlags.NoCardPoolModifications)
			&& !options.CardPools.All(static pool => pool.IsColorless)
			&& HextechInternals.IsBuiltInEnemyHexActive(Owner.RunState, "PandorasBox");
	}

	/// <summary>持有者不再遇到自己被移除的流派的海克斯，并能遇到换来的流派的海克斯。</summary>
	[HarmonyPatch]
	[PackPatch("rune.rzdiy-068.archetype-availability", "创造与匕首", Hexes = [typeof(RzdiyHex068Rune)])]
	private static class ArchetypeAvailabilityPatch
	{
		[HarmonyTargetMethod]
		private static MethodBase? TargetMethod() => HextechInternals.IsAvailableForPlayer;

		[HarmonyPostfix]
		private static void Postfix(RelicModel relic, Player player, ref bool __result)
		{
			if (player.Character is not (Silent or Regent) || player.GetRelic<RzdiyHex068Rune>() == null)
			{
				return;
			}

			(RzdiyHex068Archetype removed, RzdiyHex068Archetype gained) = RzdiyHex068Rules.GetExchange(player);
			if (removed.Includes(relic))
			{
				__result = false;
			}
			else if (gained.Includes(relic) && CrossCharacterHexes.IsAllowedInThisMode(relic.GetType()))
			{
				__result = true;
			}
		}
	}
}
