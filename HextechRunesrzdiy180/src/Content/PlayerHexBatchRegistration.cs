namespace HextechRunesrzdiy180;

/// <summary>
/// 玩家海克斯的整批登记。公开接口每登记一条都会枚举全部已加载模型来查重，一百多条在安卓上会让启动停住几十秒以上，
/// 所以这里只查重一次，再按公开接口相同的步骤（入池 → 注入存档字段 → 写登记表）调用本体内部入口。
/// </summary>
internal static class PlayerHexBatchRegistration
{
	private const string RegistrationKind = "player rune";

	/// <summary>返回失败条数；本体内部入口不全或查重不通过时返回 null 且不留下任何登记，由调用方改走公开接口。</summary>
	internal static int? TryRegister(IReadOnlyList<PlayerRuneRegistration> hexes)
	{
		if (HextechInternals.Registration is not { } registration)
		{
			return null;
		}

		PlayerRuneRegistration[] accepted;
		try
		{
			accepted = hexes.Where(hex => !registration.RejectBuiltInType(hex.Type, RegistrationKind)).ToArray();
			if (!HasUniqueModelIds(accepted) || !HasUniqueConfigEntries(accepted, registration.GetAllConfigurableRuneTypes()))
			{
				return null;
			}
		}
		catch (Exception ex)
		{
			PackLog.Warn("Registration", $"Batch validation failed: {ex.GetType().Name}: {ex.Message}");
			return null;
		}

		int failures = 0;
		foreach (PlayerRuneRegistration hex in accepted)
		{
			failures += PackCatalog.TryRegister(hex.Type, type =>
			{
				registration.RegisterPlayerRuneModels([type]);
				registration.InjectModelType(type);
				registration.RegisterPlayerRune(hex, ModInfo.Id, null);
			});
		}

		return failures;
	}

	private static bool HasUniqueModelIds(IEnumerable<PlayerRuneRegistration> hexes)
	{
		Dictionary<ModelId, Type> typesById = [];
		return LoadedModelTypes().Concat(hexes.Select(static hex => hex.Type))
			.All(type => IsUnique(typesById, type));
	}

	// 配置表只存 Entry，不含类别，因此可配置的海克斯还要求 Entry 不跨类别重复。
	private static bool HasUniqueConfigEntries(IEnumerable<PlayerRuneRegistration> hexes, IEnumerable<Type> existing)
	{
		Dictionary<ModelId, Type> typesById = [];
		Dictionary<string, string> categoriesByEntry = new(StringComparer.Ordinal);
		IEnumerable<Type> configurable = hexes
			.Where(static hex => !hex.Flags.HasFlag(PlayerRuneFlags.SelectionExcluded))
			.Select(static hex => hex.Type);
		foreach (Type type in existing.Concat(configurable).Distinct())
		{
			ModelId id = ModelDb.GetId(type);
			if (!IsUnique(typesById, type)
				|| (!categoriesByEntry.TryAdd(id.Entry, id.Category) && categoriesByEntry[id.Entry] != id.Category))
			{
				return false;
			}
		}

		return true;
	}

	private static bool IsUnique(Dictionary<ModelId, Type> typesById, Type type)
	{
		ModelId id = ModelDb.GetId(type);
		if (typesById.TryAdd(id, type))
		{
			return true;
		}

		// 同一程序集可能被加载两次，全名和程序集名都相同视为同一类型，与本体的判定一致。
		Type existing = typesById[id];
		return existing == type
			|| (existing.FullName == type.FullName && existing.Assembly.GetName().Name == type.Assembly.GetName().Name);
	}

	private static IEnumerable<Type> LoadedModelTypes()
	{
		return AppDomain.CurrentDomain.GetAssemblies()
			.Where(static assembly => !assembly.IsDynamic)
			.SelectMany(AccessTools.GetTypesFromAssembly)
			.Where(static type => type is { IsClass: true, IsAbstract: false, ContainsGenericParameters: false }
				&& typeof(AbstractModel).IsAssignableFrom(type));
	}
}
