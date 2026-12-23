using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Characters;

namespace HextechRunesrzdiy180;

/// <summary>若你为猎人，移除你毒体系，可以获得储君无色流牌和海克斯；若你为储君，移除你辉星体系，可以获得猎人小刀流牌和海克斯。</summary>
public sealed partial class RzdiyHex068Rune : RzdiyHexBatchRune
{
	// 王卡名单按原版英文卡面文本关键词完整枚举（与卡池成员逐一核对，无遗漏/多列）：
	// - 猎人毒体系：描述含 Poison 的 13 张；猎人小刀流：描述含 Shiv 的 13 张；
	// - 储君辉星体系：描述涉及 Stars 的 16 张；储君无色流：描述含 Colorless 的 6 张。
	private static readonly HashSet<string> SilentPoisonFlowCards = new(StringComparer.Ordinal)
	{
		"ACCELERANT", "BOUNCING_FLASK", "BUBBLE_BUBBLE", "CORROSIVE_WAVE", "CONCOCT", "DEADLY_POISON",
		"ENVENOM", "HAZE", "MIRAGE", "NOXIOUS_FUMES", "OUTBREAK", "POISONED_STAB", "SNAKEBITE"
	};

	private static readonly HashSet<string> RegentColorlessFlowCards = new(StringComparer.Ordinal)
	{
		"BUNDLE_OF_JOY", "HEIRLOOM_HAMMER", "LARGESSE", "MANIFEST_AUTHORITY", "QUASAR", "SPECTRUM_SHIFT"
	};

	private static readonly HashSet<string> RegentStarFlowCards = new(StringComparer.Ordinal)
	{
		"BIG_BANG", "BLACK_HOLE", "CHILD_OF_THE_STARS", "CONVERGENCE", "CRESCENT_SPEAR", "GENESIS",
		"GATHER_LIGHT", "GLOW", "HIDDEN_CACHE", "KNOCKOUT_BLOW", "RADIATE", "ROYAL_GAMBLE",
		"SHINING_STRIKE", "SOLAR_STRIKE", "THE_SEALED_THRONE", "VENERATE",
		// 以下为所有消耗辉星的牌（CanonicalStarCost > 0 或 HasStarCostX，共 23 张，与原 16 张取并集）
		"ALIGNMENT", "ASTRAL_PULSE", "CLOAK_OF_STARS", "COMET", "CONSTELLATION", "DECISIONS_DECISIONS",
		"DEVASTATE", "DYING_STAR", "FALLING_STAR", "GAMMA_BLAST", "GUIDING_STAR", "METEOR_SHOWER",
		"NEUTRON_AEGIS", "PARTICLE_WALL", "QUASAR", "REFLECT", "RESONANCE", "SEVEN_STARS",
		"STARDUST", "THE_SMITH"
	};

	private static readonly HashSet<string> SilentShivFlowCards = new(StringComparer.Ordinal)
	{
		"ACCURACY", "BLADE_DANCE", "BLADE_OF_INK", "BLADE_SYMPHONY", "CLOAK_AND_DAGGER", "FAN_OF_KNIVES",
		"HIDDEN_DAGGERS", "INFINITE_BLADES", "KNIFE_TRAP", "LEADING_STRIKE", "PHANTOM_BLADES",
		"STORM_OF_STEEL", "UP_MY_SLEEVE"
	};

	// 没有统一标签的原版遗物/锻造器：按描述文本里的“中毒”“辉星”枚举（同一关键词口径）。
	private static readonly HashSet<string> PoisonArchetypeRelicTypeNames = new(StringComparer.Ordinal)
	{
		"SneckoSkull", "TwistedFunnel", "VenomForge", "NoxiousFumesForge"
	};

	private static readonly HashSet<string> StarArchetypeRelicTypeNames = new(StringComparer.Ordinal)
	{
		"DivineDestiny", "DivineRight", "GalacticDust", "LunarPastry", "SilverStarsForge", "StarsForge"
	};

	// 180 批符文目前统一注册为 COMPREHENSIVE；对语义上明确属于这四条体系的批次符文补语义名单，和主模组 tagKey 共用。
	private static readonly HashSet<string> PoisonExtraHexTypeNames = new(StringComparer.Ordinal)
	{
		nameof(RzdiyHex065Rune)
	};

	private static readonly HashSet<string> ColorlessExtraHexTypeNames = new(StringComparer.Ordinal)
	{
		nameof(RzdiyHex005Rune), nameof(RzdiyHex066Rune), nameof(RzdiyHex087Rune)
	};

	private static readonly HashSet<string> ShivExtraHexTypeNames = new(StringComparer.Ordinal)
	{
		nameof(NinjutsuTrainingRune), nameof(RzdiyHex105Rune), nameof(RzdiyHex106Rune),
		nameof(RzdiyHex141Rune), nameof(RzdiyHex142Rune), nameof(RzdiyHex143Rune)
	};

	private static MethodInfo? _getPlayerRuneTagKey;

	protected override bool IsRoleAllowed(Player player) => IsRegentPlayer(player) || IsSilentPlayer(player);

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		bool silent = IsSilentPlayer(Owner);
		HashSet<string> ownFlow = silent ? SilentPoisonFlowCards : RegentStarFlowCards;
		List<CardModel> cardsToRemove = Owner.Deck.Cards.Where(card => ownFlow.Contains(card.Id.Entry)).ToList();
		List<RelicModel> relicsToRemove = Owner.Relics
			.Where(relic => !ReferenceEquals(relic, this) && IsOwnArchetypeHolding(relic, silent))
			.ToList();
		if (cardsToRemove.Count == 0 && relicsToRemove.Count == 0)
		{
			return;
		}

		Flash();
		foreach (CardModel card in cardsToRemove)
		{
			await CardPileCmd.RemoveFromDeck(card, showPreview: false);
		}

		// 遗物、锻造器与海克斯一并移除；快照后逐个走原版 RelicCmd.Remove（与 081/083 的移除路径一致）。
		foreach (RelicModel relic in relicsToRemove)
		{
			try
			{
				await RelicCmd.Remove(relic);
			}
			catch (Exception ex)
			{
				PackLog.Warn("Rzdiy068", $"Failed to remove own-archetype relic {relic.Id.Entry}: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}

	public override CardCreationOptions ModifyCardRewardCreationOptions(Player player, CardCreationOptions options)
	{
		if (player != Owner)
		{
			return options;
		}

		// 敌方潘多拉会在本 hook 之后把 CardPools 换成“除玩家角色外的全部角色池”。
		// 若先套上 068 的过滤器，池替换后只会剩对方体系的少数牌（与稀有度/原池不匹配，出现空奖励或异常选牌）。
		// 因此敌方潘多拉生效时让它的 otherPools 正常接管（其中已含 068 要开放的对方体系牌），不再叠我们的滤镜。
		if (ShouldDeferToEnemyPandorasBox(options))
		{
			return options;
		}

		bool silent = IsSilentPlayer(player);
		HashSet<string> allowed = silent ? RegentColorlessFlowCards : SilentShivFlowCards;
		HashSet<string> ownFlow = silent ? SilentPoisonFlowCards : RegentStarFlowCards;
		CardPoolModel otherPool = silent ? ModelDb.CardPool<RegentCardPool>() : ModelDb.CardPool<SilentCardPool>();
		if (options.CardPools.Contains(otherPool))
		{
			return options;
		}

		HashSet<CardPoolModel> originalPools = options.CardPools.ToHashSet();
		Func<CardModel, bool>? originalFilter = options.CardPoolFilter;
		options.WithCardPools(options.CardPools.Concat([otherPool]).ToList());
		options.WithFilter(card =>
			allowed.Contains(card.Id.Entry)
			|| (originalPools.Contains(card.Pool)
				&& !ownFlow.Contains(card.Id.Entry)
				&& (originalFilter == null || originalFilter(card))));
		return options;
	}

	public override IEnumerable<CardModel> ModifyMerchantCardPool(Player player, IEnumerable<CardModel> options)
	{
		if (player != Owner)
		{
			return options;
		}

		bool silent = IsSilentPlayer(player);
		HashSet<string> allowed = silent ? RegentColorlessFlowCards : SilentShivFlowCards;
		HashSet<string> ownFlow = silent ? SilentPoisonFlowCards : RegentStarFlowCards;
		List<CardModel> list = options.Where(card => !ownFlow.Contains(card.Id.Entry)).ToList();
		HashSet<ModelId> present = list.Select(static card => card.Id).ToHashSet();
		foreach (CardModel canonical in ModelDb.AllCards.Where(card => allowed.Contains(card.Id.Entry)))
		{
			if (present.Add(canonical.Id))
			{
				list.Add(canonical);
			}
		}

		return list;
	}

	private bool ShouldDeferToEnemyPandorasBox(CardCreationOptions options)
	{
		// 与 PandorasBoxEnemyHex.ModifyCardRewardCreationOptions 的生效条件保持一致（不改变非遭遇/禁改池/纯无色奖励）。
		if (options.Source != CardCreationSource.Encounter
			|| options.Flags.HasFlag(CardCreationFlags.NoCardPoolModifications)
			|| options.CardPools.All(static pool => pool.IsColorless))
		{
			return false;
		}

		try
		{
			Type? modifierType = typeof(HextechRelicBase).Assembly.GetType("HextechRunes.HextechMayhemModifier");
			if (modifierType == null)
			{
				return false;
			}

			MethodInfo? findIn = modifierType.GetMethod("FindIn", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			object? modifier = findIn?.Invoke(null, [Owner.RunState]);
			if (modifier == null)
			{
				return false;
			}

			object? active = modifierType.GetMethod("GetActiveMonsterHexes", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.Invoke(modifier, null);
			if (active is System.Collections.IEnumerable hexes)
			{
				foreach (object? kind in hexes)
				{
					if (kind?.ToString() == "PandorasBox")
					{
						PackLog.Info("Rzdiy068", "Enemy PandorasBox is active; deferring encounter card rewards to its other-character pools.");
						return true;
					}
				}
			}
		}
		catch (Exception ex)
		{
			PackLog.Warn("Rzdiy068", $"Enemy PandorasBox check failed: {ex.GetType().Name}: {ex.Message}");
		}

		return false;
	}

	private static string? GetPlayerRuneTagKey(RelicModel relic)
	{
		try
		{
			if (_getPlayerRuneTagKey == null)
			{
				Type? catalog = typeof(HextechRelicBase).Assembly.GetType("HextechRunes.HextechCatalog");
				_getPlayerRuneTagKey = catalog?.GetMethod(
					"GetPlayerRuneTagKey",
					BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
					null,
					[typeof(RelicModel)],
					null);
			}

			return _getPlayerRuneTagKey?.Invoke(null, [relic]) as string;
		}
		catch (Exception ex)
		{
			PackLog.Warn("Rzdiy068", $"Player rune tag lookup failed: {ex.GetType().Name}: {ex.Message}");
			return null;
		}
	}

	private static bool IsOwnArchetypeHolding(RelicModel relic, bool silent)
	{
		string? tag = GetPlayerRuneTagKey(relic);
		string typeName = relic.GetType().Name;
		return silent
			? tag == "POISON" || PoisonExtraHexTypeNames.Contains(typeName) || PoisonArchetypeRelicTypeNames.Contains(typeName)
			: tag == "STARLIGHT" || StarArchetypeRelicTypeNames.Contains(typeName);
	}

	private static bool IsOtherArchetypeHex(RelicModel relic, bool silent)
	{
		string? tag = GetPlayerRuneTagKey(relic);
		string typeName = relic.GetType().Name;
		return silent
			? tag == "COLORLESS" || ColorlessExtraHexTypeNames.Contains(typeName)
			: tag == "SHIV" || ShivExtraHexTypeNames.Contains(typeName);
	}

	// 标签隔离：067 持有者不能再抽到/看到自己体系的海克斯（POISON/STARLIGHT 及 180 语义名单），
	// 但可以抽到对方体系的对应海克斯（无色流/小刀流）；只影响 068 持有者本人，不按海克斯名字硬编码主模组名单。
	[HarmonyPatch]
	[PackPatch("rzdiy-hex068.archetype-tag-isolation", "创造与匕首", Hexes = [typeof(RzdiyHex068Rune)])]
	private static class ArchetypeTagAvailabilityPatch
	{
		[HarmonyTargetMethod]
		private static MethodBase? TargetMethod()
		{
			Type? catalog = typeof(HextechRelicBase).Assembly.GetType("HextechRunes.HextechCatalog");
			return catalog?.GetMethod(
				"IsAvailableForPlayer",
				BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
				null,
				[typeof(RelicModel), typeof(Player)],
				null);
		}

		[HarmonyPostfix]
		private static void Postfix(RelicModel relic, Player player, ref bool __result)
		{
			try
			{
				if (player.GetRelic<RzdiyHex068Rune>() == null)
				{
					return;
				}

				bool silent = player.Character.Id == ModelDb.GetId<Silent>();
				if (silent)
				{
					if (IsOwnArchetypeHolding(relic, true))
					{
						__result = false;
					}
					else if (IsOtherArchetypeHex(relic, true)
						&& (!RzdiyHexCrossCharacterSupport.IsMultiplayerOnlyType(relic.GetType()) || HextechRelicBase.IsNetworkMultiplayerRun()))
					{
						__result = true;
					}
				}
				else if (player.Character.Id == ModelDb.GetId<Regent>())
				{
					if (IsOwnArchetypeHolding(relic, false))
					{
						__result = false;
					}
					else if (IsOtherArchetypeHex(relic, false)
						&& (!RzdiyHexCrossCharacterSupport.IsMultiplayerOnlyType(relic.GetType()) || HextechRelicBase.IsNetworkMultiplayerRun()))
					{
						__result = true;
					}
				}
			}
			catch (Exception ex)
			{
				PackLog.Warn("Rzdiy068", $"Archetype availability isolation failed: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}
}
