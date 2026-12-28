namespace HextechRunesrzdiy220;

/// <summary>跨角色海克斯（棱镜碎片、棱光残块、多彩结晶等）共用的候选与发放。</summary>
/// <remarks>候选与发放都用本体的入口：各端得到同一份候选，联机同步也由本体完成。</remarks>
internal static class CrossCharacterHexes
{
	private const string LogTag = "CrossCharacter";
	private const PlayerRuneFlags NotConfigurable = PlayerRuneFlags.SelectionExcluded | PlayerRuneFlags.Hidden;

	// 单人时不能作为“其他角色专属”放出来的本体联机专属海克斯。
	// 角色不符和不在联机都会让本体的可用性返回 false，从结果分不出是哪一种，只能列清单；本包的用标记接口区分。
	private static readonly HashSet<Type> BaseMultiplayerOnly =
	[
		typeof(AllForYouRune),
		typeof(BlossomBladeRune),
		typeof(DiveBomberRune),
		typeof(DivineInterventionRune),
		typeof(FlexibilityRune),
		typeof(LargesseUpgradeRune),
		typeof(OurHealingRune),
		typeof(OutrageUpgradeRune),
		typeof(SonataRune)
	];

	internal static bool IsAllowedInThisMode(Type hexType)
	{
		return HextechRelicBase.IsNetworkMultiplayerRun()
			|| (!BaseMultiplayerOnly.Contains(hexType) && !typeof(IMultiplayerOnlyHex).IsAssignableFrom(hexType));
	}

	/// <summary>是否持有允许获得其他角色专属海克斯的海克斯。</summary>
	internal static bool HasUnlock(Player player)
	{
		return player.GetRelic<RzdiyHex081Rune>() != null
			|| player.GetRelic<RzdiyHex082Rune>() != null
			|| player.GetRelic<RzdiyHex083Rune>() != null;
	}

	internal static bool IsOtherCharacterExclusive(Type hexType, Player player)
	{
		return HextechInternals.GetPlayerRuneRegistrations().Any(hex => hex.Type == hexType && IsOtherCharacterExclusive(hex, player));
	}

	private static readonly Type? UpgradeRuneBase = typeof(HextechRelicBase).Assembly.GetType("HextechRunes.CardUpgradeRuneBase`1");

	internal static bool UpgradeRuneRequirementBindingAvailable => UpgradeRuneBase != null;

	/// <summary>
	/// 跨角色解锁只应绕过“角色不符”。本包符文走 IsSelectable；本体「升级：XX」符文还要检查牌组里是否有目标牌
	/// （否则会出现没有可升级牌却可选的海克斯）；其余上游符文没有额外的非角色可用性条件。
	/// </summary>
	internal static bool MeetsNonCharacterRequirements(RelicModel relic, Player player)
	{
		if (relic is PackHexRune packRune)
		{
			return packRune.IsSelectableForCrossCharacter(player);
		}

		return UpgradeRuneMeetsDeckRequirement(relic, player.Deck.Cards);
	}

	/// <summary>本体「升级：XX」类符文：检查牌组是否满足目标牌条件；非升级符文/绑定缺失时按可用处理。</summary>
	internal static bool UpgradeRuneMeetsDeckRequirement(RelicModel relic, IEnumerable<CardModel> deckCards)
	{
		MethodInfo? requirement = FindCardRequirementMethod(relic.GetType());
		if (requirement == null)
		{
			return true;
		}

		try
		{
			return requirement.Invoke(relic, [deckCards]) is true;
		}
		catch (Exception ex)
		{
			PackLog.Warn(LogTag, $"Upgrade-rune deck requirement check failed for {relic.GetType().Name}: {ex.GetType().Name}: {ex.Message}; keeping the original availability.");
			return true;
		}
	}

	internal static bool IsCardUpgradeRune(Type type)
	{
		return FindCardRequirementMethod(type) != null;
	}

	// 从具体符文的已闭合泛型基类取方法：直接对开放泛型上的 MethodInfo 调 Invoke 会因 ContainsGenericParameters 失败。
	private static MethodInfo? FindCardRequirementMethod(Type type)
	{
		if (UpgradeRuneBase == null)
		{
			return null;
		}

		for (Type? current = type; current != null; current = current.BaseType)
		{
			if (current.IsGenericType && current.GetGenericTypeDefinition() == UpgradeRuneBase)
			{
				return current.GetMethod("MeetsCardAvailabilityRequirement", BindingFlags.Instance | BindingFlags.NonPublic);
			}
		}

		return null;
	}

	/// <summary>
	/// 某稀有度里属于其他角色、当前能选到且尚未持有的海克斯。
	/// 直接复用本体候选池：禁用配置、互斥、幕次、可用性与持有情况都按正常选海克斯的同一套口径过滤，
	/// 避免「棱光残块」这类自选绕过 disabled_player_rune_ids（把玩家 ban 掉的海克斯重新放出来）。
	/// </summary>
	internal static List<Type> GetOtherCharacterExclusive(Player player, HextechRarityTier rarity)
	{
		if (HextechInternals.BuildSelectableRunePool is not { } buildPool)
		{
			PackLog.Warn(LogTag, "Other-character candidates are unavailable with this HextechRunes build; none offered.");
			return [];
		}

		return buildPool(player, rarity, (RunState)player.RunState, null)
			.Select(static relic => relic.GetType())
			.Distinct()
			.Where(type => IsOtherCharacterExclusive(type, player))
			.ToList();
	}

	internal static List<Type> GetAllConfigurable()
	{
		return HextechInternals.GetPlayerRuneRegistrations()
			.Where(IsConfigurable)
			.OrderBy(static hex => hex.Rarity)
			.Select(static hex => hex.Type)
			.ToList();
	}

	/// <summary>某稀有度里这名玩家现在能选到的全部海克斯。</summary>
	internal static List<Type> GetSelectable(Player player, HextechRarityTier rarity)
	{
		return HextechInternals.BuildSelectableRunePool?.Invoke(player, rarity, (RunState)player.RunState, null)
			.Select(static relic => relic.GetType())
			.Distinct()
			.ToList() ?? [];
	}

	/// <summary>按本体的权重抽一次三选一的候选。</summary>
	internal static List<RelicModel> RollSelectionOptions(Player player, HextechRarityTier rarity)
	{
		return HextechInternals.BuildSelectableRunesForRarity?.Invoke(player, rarity, (RunState)player.RunState, null, false) ?? [];
	}

	/// <summary>从候选里随机发放。</summary>
	/// <remarks>失败时不改用本地发放：本体可能已经发出一部分，重发会多给，联机时各端还会不一致。</remarks>
	internal static async Task ObtainRandomAsync(Player player, IReadOnlyList<Type> candidates, int count, string context)
	{
		if (count <= 0 || candidates.Count == 0)
		{
			return;
		}

		if (HextechInternals.ObtainRandomRunes is not { } obtainRandomRunes)
		{
			PackLog.Error(LogTag, $"Random hex grants are unavailable with this HextechRunes build; {context} granted nothing.");
			return;
		}

		await obtainRandomRunes(player, candidates, count, context);
	}

	private static bool IsConfigurable(PlayerRuneRegistration hex) => (hex.Flags & NotConfigurable) == 0;

	private static bool IsOtherCharacterExclusive(PlayerRuneRegistration hex, Player player)
	{
		if (hex.CharacterPool is not { } pool || pool == PackCatalog.GetCharacterPool(player) || !IsAllowedInThisMode(hex.Type))
		{
			return false;
		}

		// 本包海克斯的可用性还包含幕次等条件，不能用它判断角色，只看登记的角色池。
		return typeof(PackHexRune).IsAssignableFrom(hex.Type)
			|| ModelDb.GetById<RelicModel>(ModelDb.GetId(hex.Type)) is not HextechRelicBase relic
			|| !relic.IsAvailableForPlayer(player);
	}
}
