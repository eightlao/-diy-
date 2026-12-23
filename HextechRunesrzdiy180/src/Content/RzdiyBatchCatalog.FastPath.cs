using System.Collections;
using System.Diagnostics;
using HextechRunes;
using MegaCrit.Sts2.Core.Models;

namespace HextechRunesrzdiy180;

/// <summary>
/// round145：136 条玩家海克斯的批量登记快通道。
///
/// 背景：逐条调用 HextechRunesApi.RegisterPlayerRune 时，HextechCatalog.EnsureExternalModelIdAvailable
/// 每次都会遍历 AppDomain 里所有程序集的全部 AbstractModel 类型并计算 ModelId，
/// 再叠加逐条重建的 configurable-id 校验与 PlayerRuneMetadata 目录。
/// 桌面端实测仅这一段 136 条约 3.8 秒；Android 手机上会被放大到几十秒甚至数分钟，
/// 游戏主线程停在启动日志界面（日志永远停在「Registered 31-hex expansion content」之后，无异常）。
///
/// 这里把「同一批 136 条的 ModelId 唯一性 / Entry 跨 Category 唯一性」一次性校验，
/// 然后直接调用主模组 0.11.0 的内部登记入口（语义与公开 API 相同：pool 登记 → SavedProperty 注入 → registry）。
/// 任一步骤不可用或预校验失败时返回 null，调用方原样回退旧的逐条 public API 路径。
/// </summary>
internal static class RzdiyBatchFastRegistration
{
	private const string LogTag = "Registration";
	private const string TagKey = "COMPREHENSIVE";

	private sealed class EntryInfo
	{
		public Type Rune = null!;
		public HextechRarityTier Rarity;
		public PlayerRuneFlags Flags;
		public PlayerRuneCharacterPool? CharacterPool;
		public int CharacterOrder;
		public string TagKey = "COMPREHENSIVE";
	}

	private static readonly MethodInfo? RejectBuiltInTypeMethod = TryGetMainMethod(
		"HextechRunes.HextechExternalContentRegistry", "RejectBuiltInType", "Type,String");
	private static readonly MethodInfo? RegisterPlayerRuneMethod = TryGetMainMethod(
		"HextechRunes.HextechExternalContentRegistry", "RegisterPlayerRune", "PlayerRuneRegistration,String,Func`2");
	private static readonly MethodInfo? RegisterPlayerRuneModelsMethod = TryGetMainMethod(
		"HextechRunes.HextechModelPoolRegistrar", "RegisterPlayerRuneModels", "IEnumerable`1");
	private static readonly MethodInfo? InjectModelTypeMethod = TryGetMainMethod(
		"HextechRunes.HextechSavedPropertyBootstrap", "InjectModelType", "Type");
	private static readonly MethodInfo? GetAllConfigurableRuneTypesMethod = TryGetMainMethod(
		"HextechRunes.HextechCatalog", "GetAllConfigurableRuneTypes", "");
	private static readonly Type? PlayerRuneRegistrationType =
		typeof(HextechRunesApi).Assembly.GetType("HextechRunes.PlayerRuneRegistration", throwOnError: false);

	/// <summary>返回 null = 快通道不可用/批量预校验不通过，调用方必须走原逐条 API。返回 int = 已完成登记（含逐条 failure 计数）。</summary>
	internal static int? TryRegisterAll(
		(Type Rune, HextechRarityTier Rarity)[] entries,
		IReadOnlyDictionary<Type, PlayerRuneCharacterPool> characterPools)
	{
		Stopwatch sw = Stopwatch.StartNew();
		if (!FastPathAvailable())
		{
			return null;
		}

		List<EntryInfo> infos = new(entries.Length);
		foreach ((Type rune, HextechRarityTier rarity) in entries)
		{
			if (rune.IsAbstract || rune.ContainsGenericParameters || !typeof(HextechRelicBase).IsAssignableFrom(rune)
				|| !Enum.IsDefined(rarity))
			{
				return null;
			}

			PlayerRuneFlags flags = rune == typeof(RzdiyHex040Rune) ? PlayerRuneFlags.SelectionExcluded : PlayerRuneFlags.None;
			PlayerRuneCharacterPool? characterPool = characterPools.TryGetValue(rune, out PlayerRuneCharacterPool pool) ? pool : null;
			if (characterPool.HasValue && !Enum.IsDefined(characterPool.Value)) return null;

			bool rejected;
			try { rejected = (bool)RejectBuiltInTypeMethod.Invoke(null, new object[] { rune, "player rune" })!; }
			catch { return null; }
			if (rejected) continue;

			infos.Add(new EntryInfo { Rune = rune, Rarity = rarity, Flags = flags, CharacterPool = characterPool });
		}

		int? result = ValidateAndRegister(infos, logEach: false);
		if (result is not int failures) return null;

		PackLog.Info(LogTag, $"Registered {entries.Length} new batch player runes; {failures} failure(s); characterPool classified {characterPools.Count}; character-specific runes use their character-pool filters. (batch-fast {sw.ElapsedMilliseconds} ms)");
		return failures;
	}

	/// <summary>2026-12-23 round145：扩展包 28 条玩家海克斯同款快通道（保留逐条成功日志）。</summary>
	internal static int? TryRegisterExpansion(
		(Type Rune, HextechRarityTier Rarity, PlayerRuneCharacterPool? Pool, int Order, string Tag)[] entries)
	{
		if (!FastPathAvailable())
		{
			return null;
		}

		List<EntryInfo> infos = new(entries.Length);
		foreach ((Type rune, HextechRarityTier rarity, PlayerRuneCharacterPool? pool, int order, string tag) in entries)
		{
			if (rune.IsAbstract || rune.ContainsGenericParameters || !typeof(HextechRelicBase).IsAssignableFrom(rune)
				|| !Enum.IsDefined(rarity) || (pool.HasValue && !Enum.IsDefined(pool.Value)) || string.IsNullOrWhiteSpace(tag))
			{
				return null;
			}

			bool rejected;
			try { rejected = (bool)RejectBuiltInTypeMethod!.Invoke(null, new object[] { rune, "player rune" })!; }
			catch { return null; }
			if (rejected) continue;

			infos.Add(new EntryInfo { Rune = rune, Rarity = rarity, Flags = PlayerRuneFlags.None, CharacterPool = pool, CharacterOrder = order, TagKey = tag });
		}

		return ValidateAndRegister(infos, logEach: true);
	}

	private static bool FastPathAvailable()
	{
		return RejectBuiltInTypeMethod != null && RegisterPlayerRuneMethod != null && RegisterPlayerRuneModelsMethod != null
			&& InjectModelTypeMethod != null && GetAllConfigurableRuneTypesMethod != null && PlayerRuneRegistrationType != null;
	}

	private static int? ValidateAndRegister(List<EntryInfo> infos, bool logEach)
	{
		Stopwatch sw = Stopwatch.StartNew();
		try
		{
			if (!ValidateExternalModelIds(infos)) return null;
			if (!ValidateConfigurablePlayerRuneIds(infos)) return null;
		}
		catch
		{
			return null;
		}

		long validatedMs = sw.ElapsedMilliseconds;
		int failures = 0;
		foreach (EntryInfo info in infos)
		{
			try
			{
				RegisterPlayerRuneModelsMethod!.Invoke(null, new object[] { new Type[] { info.Rune } });
				InjectModelTypeMethod!.Invoke(null, new object[] { info.Rune });
				object registration = CreatePlayerRuneRegistration(info);
				RegisterPlayerRuneMethod!.Invoke(null, new object?[] { registration, ModInfo.Id, null });
				if (!info.CharacterPool.HasValue) { try { HextechRunesInterop.SetPlayerRunePoolLabel(info.Rune, "SPONSOR_PACK"); } catch { } }
				if (logEach) PackLog.Info(LogTag, $"Registered player rune {info.Rune.Name} ({info.Rarity}).");
			}
			catch (Exception ex)
			{
				Exception actual = ex is TargetInvocationException tie && tie.InnerException != null ? tie.InnerException : ex;
				failures++;
				PackLog.Warn(LogTag, $"Failed to register rune {info.Rune.Name}: {actual.GetType().Name}: {actual.Message}");
			}
		}

		if (!logEach)
		{
			PackLog.Info(LogTag, $"[batch-fast] {infos.Count} runes validated+registered in {sw.ElapsedMilliseconds} ms (validate {validatedMs} ms).");
		}

		return failures;
	}

	private static object CreatePlayerRuneRegistration(EntryInfo info)
	{
		return Activator.CreateInstance(
			PlayerRuneRegistrationType!,
			BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
			null,
			new object?[] { info.Rune, info.Rarity, info.Flags, info.CharacterPool, info.CharacterOrder, info.TagKey },
			null)!;
	}

	private static bool ValidateExternalModelIds(List<EntryInfo> infos)
	{
		Dictionary<ModelId, Type> seen = new();
		foreach (Type type in EnumerateLoadedAbstractModelTypes())
		{
			ModelId id = ModelDb.GetId(type);
			if (seen.TryGetValue(id, out Type? existing) && !IsSame(existing, type)) return false;
			seen[id] = type;
		}

		foreach (EntryInfo info in infos)
		{
			ModelId id = ModelDb.GetId(info.Rune);
			if (seen.TryGetValue(id, out Type? existing) && !IsSame(existing, info.Rune)) return false;
			seen[id] = info.Rune;
		}

		return true;
	}

	private static bool ValidateConfigurablePlayerRuneIds(List<EntryInfo> infos)
	{
		HashSet<Type> candidates = new();
		foreach (Type existing in (IEnumerable)GetAllConfigurableRuneTypesMethod!.Invoke(null, null)!)
		{
			candidates.Add(existing);
		}
		foreach (EntryInfo info in infos)
		{
			if ((info.Flags & PlayerRuneFlags.SelectionExcluded) == 0) candidates.Add(info.Rune);
		}

		Dictionary<ModelId, Type> byId = new();
		Dictionary<string, string> categoryByEntry = new(StringComparer.Ordinal);
		foreach (Type type in candidates)
		{
			ModelId id = ModelDb.GetId(type);
			if (byId.TryGetValue(id, out Type? existing) && !IsSame(existing, type)) return false;
			byId[id] = type;
			if (categoryByEntry.TryGetValue(id.Entry, out string? category))
			{
				if (!string.Equals(category, id.Category, StringComparison.Ordinal)) return false;
			}
			else
			{
				categoryByEntry[id.Entry] = id.Category;
			}
		}

		return true;
	}

	private static IEnumerable<Type> EnumerateLoadedAbstractModelTypes()
	{
		Type abstractModelType = typeof(AbstractModel);
		foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
		{
			if (assembly.IsDynamic) continue;
			Type[] types;
			try { types = assembly.GetTypes(); }
			catch (ReflectionTypeLoadException ex)
			{
				types = ex.Types.Where(static type => type != null).Cast<Type>().ToArray();
			}
			foreach (Type type in types)
			{
				if (type.IsClass && !type.IsAbstract && !type.ContainsGenericParameters && abstractModelType.IsAssignableFrom(type))
				{
					yield return type;
				}
			}
		}
	}

	private static bool IsSame(Type left, Type right)
	{
		return left == right
			|| (string.Equals(left.FullName, right.FullName, StringComparison.Ordinal)
				&& string.Equals(left.Assembly.GetName().Name, right.Assembly.GetName().Name, StringComparison.Ordinal));
	}

	private static MethodInfo? TryGetMainMethod(string declaringTypeName, string methodName, string parameterSignature)
	{
		try
		{
			Type? type = typeof(HextechRunesApi).Assembly.GetType(declaringTypeName, throwOnError: false);
			if (type == null) return null;
			foreach (MethodInfo method in type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
			{
				if (!string.Equals(method.Name, methodName, StringComparison.Ordinal)) continue;
				if (string.Equals(SignatureOf(method), parameterSignature, StringComparison.Ordinal)) return method;
			}
			return null;
		}
		catch
		{
			return null;
		}
	}

	private static string SignatureOf(MethodInfo method)
	{
		return string.Join(",", method.GetParameters().Select(static p => p.ParameterType.Name));
	}
}
