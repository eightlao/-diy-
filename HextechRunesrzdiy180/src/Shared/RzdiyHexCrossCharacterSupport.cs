using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Saves;

namespace HextechRunesrzdiy180;

/// <summary>
/// 跨角色海克斯（081/082/083 共用）与随机海克斯发放的反射桥。
/// HextechRunes 的元数据目录和 RuneGrantHelper 都是 internal，独立包编译期访问不到；
/// 这里按类型名解析，找不到时安全退化为空操作/本地发放，不抛异常。
/// </summary>
internal static class RzdiyHexCrossCharacterSupport
{
	// 联机专属海克斯：单人时不得作为 081/082/083 的“其他角色专属”候选，也不能被其可用性放行。
	// 来源：原版 IsNetworkMultiplayer 可用的角色池符文 + 官方 4 个联机专属 + 本批 IsNetworkMultiplayer 限制的 8 个。
	private static readonly HashSet<Type> MultiplayerOnlyTypes =
	[
		typeof(InfectedPrismRune), typeof(HarmonicResonanceRune), typeof(DivineResonanceRune), typeof(EternalEchoRune),
		typeof(AllForYouRune), typeof(BlossomBladeRune), typeof(DiveBomberRune), typeof(DivineInterventionRune),
		typeof(FlexibilityRune), typeof(LargesseUpgradeRune), typeof(OurHealingRune), typeof(OutrageUpgradeRune), typeof(SonataRune),
		typeof(RzdiyHex002Rune), typeof(RzdiyHex003Rune), typeof(RzdiyHex004Rune), typeof(RzdiyHex005Rune), typeof(RzdiyHex006Rune),
		typeof(RzdiyHex047Rune), typeof(RzdiyHex127Rune), typeof(RzdiyHex133Rune),
		typeof(RzdiyHex055Rune)
	];

	internal static bool IsMultiplayerOnlyType(Type runeType) => MultiplayerOnlyTypes.Contains(runeType);

	private static readonly object MetadataLock = new();
	private static bool _metadataResolved;
	private static object? _metadata;

	internal static bool HasUnlock(Player player)
	{
		return player.GetRelic<RzdiyHex081Rune>() != null
			|| player.GetRelic<RzdiyHex082Rune>() != null
			|| player.GetRelic<RzdiyHex083Rune>() != null;
	}

	private static object? GetMetadata()
	{
		if (_metadataResolved)
		{
			return _metadata;
		}

		lock (MetadataLock)
		{
			if (_metadataResolved)
			{
				return _metadata;
			}

			try
			{
				Type? registry = typeof(HextechRelicBase).Assembly.GetType("HextechRunes.HextechContentRegistry");
				_metadata = registry?
					.GetProperty("PlayerRuneMetadata", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?
					.GetValue(null);
			}
			catch (Exception ex)
			{
				PackLog.Warn("RzdiyCrossCharacter", $"Player rune metadata unavailable: {ex.GetType().Name}: {ex.Message}");
				_metadata = null;
			}

			_metadataResolved = true;
			return _metadata;
		}
	}

	private static IReadOnlyDictionary<HextechRarityTier, IReadOnlyList<Type>>? GetTypesByRarity(object metadata)
	{
		return metadata.GetType().GetProperty("TypesByRarity")?.GetValue(metadata)
			as IReadOnlyDictionary<HextechRarityTier, IReadOnlyList<Type>>;
	}

	private static IReadOnlySet<Type>? GetCharacterSpecificTypes(object metadata)
	{
		return metadata.GetType().GetProperty("CharacterSpecificTypes")?.GetValue(metadata) as IReadOnlySet<Type>;
	}

	private static IReadOnlyDictionary<PlayerRuneCharacterPool, IReadOnlyList<Type>>? GetTypesByCharacter(object metadata)
	{
		return metadata.GetType().GetProperty("TypesByCharacter")?.GetValue(metadata)
			as IReadOnlyDictionary<PlayerRuneCharacterPool, IReadOnlyList<Type>>;
	}

	private static bool IsConfigurable(object metadata, Type type)
	{
		try
		{
			object? result = metadata.GetType()
				.GetMethod("IsConfigurable", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?
				.Invoke(metadata, [type]);
			return result is true;
		}
		catch (Exception)
		{
			return false;
		}
	}

	private static PlayerRuneCharacterPool? GetPlayerCharacterPool(Player player)
	{
		ModelId id = player.Character.Id;
		if (id == ModelDb.GetId<Ironclad>()) return PlayerRuneCharacterPool.Ironclad;
		if (id == ModelDb.GetId<Silent>()) return PlayerRuneCharacterPool.Silent;
		if (id == ModelDb.GetId<Regent>()) return PlayerRuneCharacterPool.Regent;
		if (id == ModelDb.GetId<Defect>()) return PlayerRuneCharacterPool.Defect;
		if (id == ModelDb.GetId<Necrobinder>()) return PlayerRuneCharacterPool.Necrobinder;
#if STS2_113_OR_NEWER
		if (id == ModelDb.GetId<Fool>()) return PlayerRuneCharacterPool.Fool;
#endif
		return null;
	}

	private static bool IsAvailable(Type runeType, Player player)
	{
		try
		{
			RelicModel relic = ModelDb.GetById<RelicModel>(ModelDb.GetId(runeType));
			return relic is HextechRelicBase hextechRelic && hextechRelic.IsAvailableForPlayer(player);
		}
		catch (Exception)
		{
			return false;
		}
	}

	private static bool IsOtherRoleCharacterSpecific(object metadata, Type runeType, Player player)
	{
		IReadOnlySet<Type>? specific = GetCharacterSpecificTypes(metadata);
		if (specific == null || !specific.Contains(runeType))
		{
			return false;
		}

		IReadOnlyDictionary<PlayerRuneCharacterPool, IReadOnlyList<Type>>? byCharacter = GetTypesByCharacter(metadata);
		if (byCharacter == null)
		{
			return false;
		}

		PlayerRuneCharacterPool? myPool = GetPlayerCharacterPool(player);
		foreach ((PlayerRuneCharacterPool pool, IReadOnlyList<Type> types) in byCharacter)
		{
			if (types.Contains(runeType))
			{
				return myPool != pool;
			}
		}

		return false;
	}

	internal static bool IsOtherCharacterExclusiveType(Type runeType, Player player)
	{
		if (!HextechRelicBase.IsNetworkMultiplayerRun() && IsMultiplayerOnlyType(runeType))
		{
			return false;
		}

		object? metadata = GetMetadata();
		if (metadata == null)
		{
			return false;
		}

		if (typeof(RzdiyHexBatchRune).IsAssignableFrom(runeType))
		{
			// 2026-12-22 round129：071 真.铁斩波是通用海克斯，新增了按牌组（是否存在可附魔打击）的动态可用性；
			// 动态不可用不能当成「其他角色专属」被 081/082/083 的解锁/候选池重新放出来。
			if (runeType == typeof(RzdiyHex071Rune)) return false;

			// round136：不能再用「IsAvailable=false」直接当其他角色专属——049 的 IsRoleAllowed 还带「仅第一幕」、
			// 032 本身是通用单幕限制，会把非角色条件误判成其他角色专属（081/083 会把 049 当别人的符文发给 Defect 等）。
			// 用注册表自己记录的 CharacterPools（47 条角色专属；无角色池=通用/条件型）判定。
			PlayerRuneCharacterPool? requiredPool = HextechRunesrzdiy180.RzdiyBatchCatalog.GetCharacterPool(runeType);
			if (requiredPool is not { } pool)
			{
				return false;
			}
			return GetPlayerCharacterPool(player) != pool;
		}

		return IsOtherRoleCharacterSpecific(metadata, runeType, player) && !IsAvailable(runeType, player);
	}

	internal static List<Type> GetOtherCharacterExclusiveTypes(Player player, HextechRarityTier rarity)
	{
		List<Type> result = [];
		try
		{
			object? metadata = GetMetadata();
			if (metadata == null)
			{
				return result;
			}

			IReadOnlyDictionary<HextechRarityTier, IReadOnlyList<Type>>? byRarity = GetTypesByRarity(metadata);
			if (byRarity == null || !byRarity.TryGetValue(rarity, out IReadOnlyList<Type>? types))
			{
				return result;
			}

			HashSet<ModelId> owned = player.Relics.Select(static relic => relic.Id).ToHashSet();
			foreach (Type type in types)
			{
				if (!IsConfigurable(metadata, type) || owned.Contains(ModelDb.GetId(type)))
				{
					continue;
				}

				if (IsOtherCharacterExclusiveType(type, player))
				{
					result.Add(type);
				}
			}
		}
		catch (Exception ex)
		{
			PackLog.Warn("RzdiyCrossCharacter", $"Failed to build other-character rune candidates: {ex.GetType().Name}: {ex.Message}");
		}

		return result;
	}

	internal static List<Type> GetAllConfigurableTypes()
	{
		List<Type> result = [];
		try
		{
			object? metadata = GetMetadata();
			if (metadata != null)
			{
				IReadOnlyDictionary<HextechRarityTier, IReadOnlyList<Type>>? byRarity = GetTypesByRarity(metadata);
				if (byRarity != null)
				{
					foreach (Type type in byRarity.Values.SelectMany(static list => list))
					{
						if (IsConfigurable(metadata, type) && !result.Contains(type))
						{
							result.Add(type);
						}
					}
				}
			}

			if (result.Count == 0)
			{
				result = typeof(HextechRelicBase).Assembly.GetTypes()
					.Where(static type => !type.IsAbstract && typeof(HextechRelicBase).IsAssignableFrom(type))
					.ToList();
			}
		}
		catch (Exception ex)
		{
			PackLog.Warn("RzdiyCrossCharacter", $"Failed to build configurable rune list: {ex.GetType().Name}: {ex.Message}");
		}

		return result;
	}

	internal static List<RelicModel> BuildSelectionOptions(Player player, HextechRarityTier rarity)
	{
		try
		{
			Type? builder = typeof(HextechRelicBase).Assembly.GetType("HextechRunes.HextechRunePoolBuilder");
			MethodInfo? method = builder?.GetMethod("BuildSelectableRunesForRarity", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (method != null)
			{
				object? result = method.Invoke(null, [player, rarity, (RunState)player.RunState, null, false]);
				if (result is IEnumerable<RelicModel> options)
				{
					return options.ToList();
				}
			}
		}
		catch (Exception ex)
		{
			PackLog.Warn("RzdiyCrossCharacter", $"Pool builder unavailable for {rarity}: {ex.GetType().Name}: {ex.Message}");
		}

		return BuildSelectionOptionsLocally(player, rarity);
	}

	internal static List<Type> GetSelectableRuneTypesForRarity(Player player, HextechRarityTier rarity)
	{
		try
		{
			Type? builder = typeof(HextechRelicBase).Assembly.GetType("HextechRunes.HextechRunePoolBuilder");
			MethodInfo? method = builder?.GetMethod("BuildSelectableRunePool", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (method != null)
			{
				object? result = method.Invoke(null, [player, rarity, (RunState)player.RunState, null]);
				if (result is IEnumerable<RelicModel> models)
				{
					return models.Select(static model => model.GetType()).Distinct().ToList();
				}
			}
		}
		catch (Exception ex)
		{
			PackLog.Warn("RzdiyCrossCharacter", $"Selectable rune pool unavailable for {rarity}: {ex.GetType().Name}: {ex.Message}");
		}

		object? metadata = GetMetadata();
		if (metadata != null && GetTypesByRarity(metadata) is { } byRarity && byRarity.TryGetValue(rarity, out IReadOnlyList<Type>? types))
		{
			return types.Where(type => IsConfigurable(metadata, type)).ToList();
		}

		return [];
	}

	private static List<RelicModel> BuildSelectionOptionsLocally(Player player, HextechRarityTier rarity)
	{
		List<Type> types = GetOtherCharacterExclusiveTypes(player, rarity);
		List<Type> normal = GetAllConfigurableTypes().Where(type => !types.Contains(type)).ToList();
		List<Type> candidates = [.. normal, .. types];
		List<Type> available = candidates
			.Where(type => IsAvailable(type, player) || types.Contains(type))
			.Where(type => player.Relics.All(relic => relic.Id != ModelDb.GetId(type)))
			.Distinct()
			.ToList();
		if (available.Count == 0)
		{
			return [];
		}

		List<Type> picked = HextechStableRandom.PickDistinct(
			available,
			Math.Min(3, available.Count),
			(RunState)player.RunState,
			static type => ModelDb.GetId(type).Entry,
			"rzdiy-hex083-options",
			HextechStableRandom.PlayerKey(player),
			rarity.ToString());
		return picked.Select(static type => ModelDb.GetById<RelicModel>(ModelDb.GetId(type)).ToMutable()).ToList();
	}

	internal static async Task ObtainRandomRunes(Player player, IReadOnlyList<Type> candidateTypes, int count, string context)
	{
		if (count <= 0 || candidateTypes.Count == 0)
		{
			return;
		}

		try
		{
			Type? helper = typeof(HextechRelicBase).Assembly.GetType("HextechRunes.HextechRuneGrantHelper");
			MethodInfo? method = helper?
				.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
				.FirstOrDefault(static candidate =>
				{
					if (candidate.Name != "ObtainRandomRunes") return false;
					ParameterInfo[] parameters = candidate.GetParameters();
					return parameters.Length == 4
						&& parameters[0].ParameterType == typeof(Player)
						&& parameters[1].ParameterType == typeof(IEnumerable<Type>)
						&& parameters[2].ParameterType == typeof(int)
						&& parameters[3].ParameterType == typeof(string);
				});
			if (method != null)
			{
				Task task = (Task)method.Invoke(null, [player, candidateTypes, count, context])!;
				await task;
				return;
			}
		}
		catch (Exception ex)
		{
			PackLog.Warn("RzdiyCrossCharacter", $"Random rune grant helper failed ({context}); falling back to local grant. {ex.GetType().Name}: {ex.Message}");
		}

		await ObtainRandomRunesLocally(player, candidateTypes, count, context);
	}

	private static async Task ObtainRandomRunesLocally(Player player, IReadOnlyList<Type> candidateTypes, int count, string context)
	{
		List<Type> pool = candidateTypes
			.Where(type => player.Relics.All(relic => relic.Id != ModelDb.GetId(type)))
			.Distinct()
			.ToList();
		if (pool.Count == 0)
		{
			return;
		}

		List<Type> picked = HextechStableRandom.PickDistinct(
			pool,
			count,
			(RunState)player.RunState,
			static type => ModelDb.GetId(type).Entry,
			"rzdiy-cross-character-grant",
			HextechStableRandom.PlayerKey(player),
			context);
		foreach (Type type in picked)
		{
			RelicModel relic = ModelDb.GetById<RelicModel>(ModelDb.GetId(type)).ToMutable();
			SaveManager.Instance.MarkRelicAsSeen(relic);
			await RelicCmd.Obtain(relic, player);
		}
	}
}
