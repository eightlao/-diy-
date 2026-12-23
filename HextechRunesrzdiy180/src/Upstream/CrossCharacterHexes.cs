namespace HextechRunesrzdiy180;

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

	/// <summary>某稀有度里属于其他角色、且尚未持有的海克斯。</summary>
	internal static List<Type> GetOtherCharacterExclusive(Player player, HextechRarityTier rarity)
	{
		HashSet<ModelId> owned = player.Relics.Select(static relic => relic.Id).ToHashSet();
		return HextechInternals.GetPlayerRuneRegistrations()
			.Where(hex => hex.Rarity == rarity
				&& IsConfigurable(hex)
				&& !owned.Contains(ModelDb.GetId(hex.Type))
				&& IsOtherCharacterExclusive(hex, player))
			.Select(static hex => hex.Type)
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
