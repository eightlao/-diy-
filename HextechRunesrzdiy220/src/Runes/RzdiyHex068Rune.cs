using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunesrzdiy220;

/// <summary>
/// 「创造与匕首」（猎人、储君）：猎人移除自己的毒体系，改为能获得储君的无色牌和海克斯；储君移除自己的辉星体系，改为能获得猎人的小刀牌和海克斯。
/// </summary>
public sealed class RzdiyHex068Rune : PackHexRune
{
	/// <summary>一个流派的牌、遗物（含锻造器）与海克斯。</summary>
	/// <remarks>
	/// 原版的牌和遗物没有流派标记，按描述里的关键词逐一列出。海克斯先看登记的流派标签，
	/// <paramref name="Hexes"/> 只列没有用流派标签登记的本包海克斯。
	/// </remarks>
	private sealed record Archetype(string HexTagKey, HashSet<Type> Cards, HashSet<Type> Relics, HashSet<Type> Hexes)
	{
		internal bool Includes(CardModel card) => Cards.Contains(card.GetType());

		internal bool Includes(RelicModel relic)
		{
			return Relics.Contains(relic.GetType())
				|| Hexes.Contains(relic.GetType())
				|| HextechInternals.GetPlayerRuneTagKey?.Invoke(relic) == HexTagKey;
		}
	}

	private static readonly Archetype Poison = new(
		"POISON",
		[
			typeof(Accelerant), typeof(BouncingFlask), typeof(BubbleBubble), typeof(CorrosiveWave), typeof(Concoct),
			typeof(DeadlyPoison), typeof(Envenom), typeof(Haze), typeof(Mirage), typeof(NoxiousFumes), typeof(Outbreak),
			typeof(PoisonedStab), typeof(Snakebite)
		],
		[typeof(SneckoSkull), typeof(TwistedFunnel), typeof(VenomForge), typeof(NoxiousFumesForge)],
		[typeof(RzdiyHex065Rune)]);

	// 描述提到辉星的牌，加上所有消耗辉星的牌。
	private static readonly Archetype Starlight = new(
		"STARLIGHT",
		[
			typeof(BigBang), typeof(BlackHole), typeof(ChildOfTheStars), typeof(Convergence), typeof(CrescentSpear),
			typeof(Genesis), typeof(GatherLight), typeof(Glow), typeof(HiddenCache), typeof(KnockoutBlow), typeof(Radiate),
			typeof(RoyalGamble), typeof(ShiningStrike), typeof(SolarStrike), typeof(TheSealedThrone), typeof(Venerate),
			typeof(Alignment), typeof(AstralPulse), typeof(CloakOfStars), typeof(Comet), typeof(Constellation),
			typeof(DecisionsDecisions), typeof(Devastate), typeof(DyingStar), typeof(FallingStar), typeof(GammaBlast),
			typeof(GuidingStar), typeof(MeteorShower), typeof(NeutronAegis), typeof(ParticleWall), typeof(Quasar),
			typeof(Reflect), typeof(Resonance), typeof(SevenStars), typeof(Stardust), typeof(TheSmith)
		],
		[
			typeof(DivineDestiny), typeof(DivineRight), typeof(GalacticDust), typeof(LunarPastry), typeof(SilverStarsForge),
			typeof(StarsForge)
		],
		[]);

	private static readonly Archetype Colorless = new(
		"COLORLESS",
		[
			typeof(BundleOfJoy), typeof(HeirloomHammer), typeof(Largesse), typeof(ManifestAuthority), typeof(Quasar),
			typeof(SpectrumShift)
		],
		[],
		[typeof(RzdiyHex005Rune), typeof(RzdiyHex066Rune), typeof(RzdiyHex087Rune)]);

	private static readonly Archetype Shiv = new(
		"SHIV",
		[
			typeof(Accuracy), typeof(BladeDance), typeof(BladeOfInk), typeof(BladeSymphony), typeof(CloakAndDagger),
			typeof(FanOfKnives), typeof(HiddenDaggers), typeof(InfiniteBlades), typeof(KnifeTrap), typeof(LeadingStrike),
			typeof(PhantomBlades), typeof(StormOfSteel), typeof(UpMySleeve)
		],
		[],
		[
			typeof(NinjutsuTrainingRune), typeof(RzdiyHex105Rune), typeof(RzdiyHex106Rune), typeof(RzdiyHex141Rune),
			typeof(RzdiyHex142Rune), typeof(RzdiyHex143Rune)
		]);

	protected override bool IsSelectable(Player player) => IsRegentPlayer(player) || IsSilentPlayer(player);

	public override bool HasUponPickupEffect => true;

	private static (Archetype Removed, Archetype Gained) GetExchange(Player player)
	{
		return player.Character is Silent ? (Poison, Colorless) : (Starlight, Shiv);
	}

	public override async Task AfterObtained()
	{
		Archetype removed = GetExchange(Owner).Removed;
		List<CardModel> cards = Owner.Deck.Cards.Where(removed.Includes).ToList();
		List<RelicModel> relics = Owner.Relics.Where(relic => relic != this && removed.Includes(relic)).ToList();
		if (cards.Count == 0 && relics.Count == 0)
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

		(Archetype removed, Archetype gained) = GetExchange(player);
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

		(Archetype removed, Archetype gained) = GetExchange(player);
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

			(Archetype removed, Archetype gained) = GetExchange(player);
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
