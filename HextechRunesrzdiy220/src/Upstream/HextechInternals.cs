using Godot;
using MegaCrit.Sts2.addons.mega_text;
using System.Collections;

namespace HextechRunesrzdiy220;

/// <summary>
/// 本体 <c>internal</c> 成员的唯一访问处，按 HextechRunes 0.11.0 核对。其他文件不直接按字符串取本体成员。
/// </summary>
/// <remarks>
/// 能用 <see cref="HextechRunesApi"/>、<see cref="HextechRunesInterop"/> 的一律用公开接口，这里只放公开接口没有的。
/// 成员缺失时对应属性为 null，并由启动摘要列出；调用方必须处理 null。
/// </remarks>
internal static class HextechInternals
{
	// 本体的 HextechRuneConfiguration.InfiniteRerollLimit。
	private const int UnlimitedRerolls = -1;

	private static readonly Assembly Base = typeof(HextechRunesApi).Assembly;

	private static readonly Type? Catalog = FindType("HextechCatalog");
	private static readonly Type? ContentRegistry = FindType("HextechContentRegistry");
	private static readonly Type? ExternalContentRegistry = FindType("HextechExternalContentRegistry");
	private static readonly Type? MayhemModifier = FindType("HextechMayhemModifier");
	private static readonly Type? MonsterHexCatalog = FindType("MonsterHexCatalog");
	private static readonly Type? RunePoolBuilder = FindType("HextechRunePoolBuilder");
	private static readonly Type? SelectionCoordinator = FindType("HextechRuneSelectionCoordinator");
	private static readonly Type? SelectionScreen = FindType("HextechRuneSelectionScreen");
	private static readonly Type? SyncedRelicChoice = FindType("HextechSyncedRelicChoice");
	private static readonly Type? ChoiceCodec = FindType("HextechChoiceCodec");

	// ---- 登记 ----

	/// <summary>整批登记所需的内部入口；任一缺失时整体为 null，调用方改用公开接口。</summary>
	internal static RegistrationEntryPoints? Registration { get; } = RegistrationEntryPoints.TryCreate();

	internal sealed record RegistrationEntryPoints(
		Func<Type, string, bool> RejectBuiltInType,
		Action<PlayerRuneRegistration, string?, Func<Player, bool>?> RegisterPlayerRune,
		Action<IEnumerable<Type>> RegisterPlayerRuneModels,
		Action<Type> InjectModelType,
		Func<IReadOnlyList<Type>> GetAllConfigurableRuneTypes)
	{
		internal static RegistrationEntryPoints? TryCreate()
		{
			var rejectBuiltInType = Bind<Func<Type, string, bool>>(ExternalContentRegistry, "RejectBuiltInType");
			var registerPlayerRune = Bind<Action<PlayerRuneRegistration, string?, Func<Player, bool>?>>(ExternalContentRegistry, "RegisterPlayerRune");
			var registerModels = Bind<Action<IEnumerable<Type>>>(FindType("HextechModelPoolRegistrar"), "RegisterPlayerRuneModels");
			var injectModelType = Bind<Action<Type>>(FindType("HextechSavedPropertyBootstrap"), "InjectModelType");
			var getConfigurableTypes = Bind<Func<IReadOnlyList<Type>>>(Catalog, "GetAllConfigurableRuneTypes");
			return rejectBuiltInType != null && registerPlayerRune != null && registerModels != null && injectModelType != null && getConfigurableTypes != null
				? new RegistrationEntryPoints(rejectBuiltInType, registerPlayerRune, registerModels, injectModelType, getConfigurableTypes)
				: null;
		}
	}

	// ---- 海克斯目录与候选池 ----

	/// <summary>候选池、配置与发放共用的可用性入口；只作补丁目标。</summary>
	internal static MethodInfo? IsAvailableForPlayer { get; } = FindMethod(Catalog, "IsAvailableForPlayer", typeof(RelicModel), typeof(Player));

	internal static Func<RelicModel, string>? GetPlayerRuneTagKey { get; } = Bind<Func<RelicModel, string>>(Catalog, "GetPlayerRuneTagKey");

	internal static Func<RelicModel?, bool>? IsHextechManagedRelic { get; } = Bind<Func<RelicModel?, bool>>(Catalog, "IsHextechManagedRelic");

	/// <summary>某稀有度当前能选到的全部海克斯（已按配置、幕次、角色和持有情况过滤）。</summary>
	internal static Func<Player, HextechRarityTier, RunState, IReadOnlySet<ModelId>?, List<RelicModel>>? BuildSelectableRunePool { get; } =
		Bind<Func<Player, HextechRarityTier, RunState, IReadOnlySet<ModelId>?, List<RelicModel>>>(RunePoolBuilder, "BuildSelectableRunePool");

	/// <summary>按本体的权重抽出一次三选一候选。</summary>
	internal static Func<Player, HextechRarityTier, RunState, IReadOnlySet<ModelId>?, bool, List<RelicModel>>? BuildSelectableRunesForRarity { get; } =
		Bind<Func<Player, HextechRarityTier, RunState, IReadOnlySet<ModelId>?, bool, List<RelicModel>>>(RunePoolBuilder, "BuildSelectableRunesForRarity");

	/// <summary>初始三选一（单机/稳定哈希）与重随的补丁目标。</summary>
	internal static MethodInfo? BuildSelectableRunesForRarityMethod { get; } = FindMethod(RunePoolBuilder, "BuildSelectableRunesForRarity", typeof(Player), typeof(HextechRarityTier), typeof(RunState), typeof(IReadOnlySet<ModelId>), typeof(bool));

	internal static MethodInfo? BuildStableSelectableRunesForRarityMethod { get; } = FindMethod(RunePoolBuilder, "BuildStableSelectableRunesForRarity", typeof(Player), typeof(HextechRarityTier), typeof(RunState), typeof(int), typeof(IReadOnlySet<ModelId>), typeof(bool));

	internal static MethodInfo? BuildSelectionWeightsMethod { get; } = FindMethodByArity(RunePoolBuilder, "BuildSelectionWeights", 6);

	internal static MethodInfo? BuildRerollCandidatesMethod { get; } = FindMethodByArity(SelectionCoordinator, "BuildRerollCandidates", 7);

	internal static MethodInfo? RerollSingleOptionAndTrackMethod { get; } = FindMethodByArity(SelectionCoordinator, "RerollSingleOptionAndTrack", 8);

	internal static MethodInfo? RerollSingleOptionMethod { get; } = FindMethodByArity(SelectionCoordinator, "RerollSingleOption", 12);

	internal static MethodInfo? RerollSingleOptionAndTrackMultiplayerMethod { get; } = FindMethodByArity(SelectionCoordinator, "RerollSingleOptionAndTrackMultiplayer", 10);

	internal delegate List<int> BuildRuneTagWeightsDelegate(
		IReadOnlyList<RelicModel> pool,
		IReadOnlyDictionary<string, int> tagCounts,
		bool useEndlessTagWindow,
		out int totalWeight);

	internal static BuildRuneTagWeightsDelegate? BuildRuneTagWeights { get; } = Bind<BuildRuneTagWeightsDelegate>(RunePoolBuilder, "BuildRuneTagWeights");

	internal static Func<RelicModel, ModelId?, bool>? IsRuneForCharacter { get; } = Bind<Func<RelicModel, ModelId?, bool>>(RunePoolBuilder, "IsRuneForCharacter");

	internal static Func<Player, RelicModel, RelicModel>? CreateSelectableRuneOption { get; } =
		Bind<Func<Player, RelicModel, RelicModel>>(RunePoolBuilder, "CreateSelectableRuneOption");

	/// <summary>随机发放海克斯；联机时由本体完成同步。</summary>
	internal static Func<Player, IEnumerable<Type>, int, string, Task>? ObtainRandomRunes { get; } =
		Bind<Func<Player, IEnumerable<Type>, int, string, Task>>(FindType("HextechRuneGrantHelper"), "ObtainRandomRunes");

	private static readonly PropertyInfo? PlayerRuneMetadata = FindProperty(ContentRegistry, "PlayerRuneMetadata");
	private static readonly PropertyInfo? PlayerRuneRegistrations = FindProperty(FindType("PlayerRuneMetadataCatalog"), "Registrations");

	/// <summary>本体与全部拓展包登记过的玩家海克斯，按登记顺序。</summary>
	internal static IReadOnlyList<PlayerRuneRegistration> GetPlayerRuneRegistrations()
	{
		return PlayerRuneMetadata?.GetValue(null) is { } metadata
			&& PlayerRuneRegistrations?.GetValue(metadata) is IReadOnlyList<PlayerRuneRegistration> registrations
				? registrations
				: [];
	}

	// ---- 敌方海克斯。MonsterHexKind 是本体内部枚举，这里一律用它的整数值。 ----

	private static readonly PropertyInfo? MonsterHexMetadata = FindProperty(ContentRegistry, "MonsterHexMetadata");
	private static readonly PropertyInfo? IconRelicTypes = FindProperty(FindType("MonsterHexMetadataCatalog"), "IconRelicTypes");
	private static readonly Func<IRunState?, object?>? FindModifier = Bind<Func<IRunState?, object?>>(MayhemModifier, "FindIn");
	private static readonly MethodInfo? GetActiveMonsterHexes = FindMethod(MayhemModifier, "GetActiveMonsterHexes");
	private static readonly MethodInfo? GetMonsterHexesForAct = FindMethod(MayhemModifier, "GetMonsterHexesForAct", typeof(int));
	private static readonly MethodInfo? GetActiveMonsterHexesBeforeAct = FindMethod(MayhemModifier, "GetActiveMonsterHexesBeforeAct", typeof(int));

	/// <summary>当前局的 HextechMayhemModifier；未启用或尚未挂上时为 null。</summary>
	internal static object? GetMayhemModifier(IRunState? runState)
	{
		return FindModifier?.Invoke(runState);
	}

	internal static MethodInfo? GetEnemyHexHoverTips { get; } = FindMethodByArity(MonsterHexCatalog, "GetEnemyHexHoverTips", 1);

	/// <summary>敌方海克斯的展示遗物（标题/图标）；悬浮提示只取主描述时用。</summary>
	internal static MethodInfo? GetEnemyHexIconRelic { get; } = FindMethodByArity(MonsterHexCatalog, "GetIconRelicForMonsterHex", 1);

	/// <summary>敌方海克斯的 enemyDescription 成品文本（已做玩家数缩放与变量替换）。</summary>
	internal static MethodInfo? GetEnemyHexDescriptionFormatted { get; } = FindMethodByArity(MonsterHexCatalog, "GetEnemyHexDescriptionFormatted", 1);

	/// <summary>本幕敌方海克斯落定（含玩家调整后的最终集合）；火堆诅咒清字迹用。</summary>
	internal static MethodInfo? SetMonsterHexesForAct { get; } = FindMethodByArity(MayhemModifier, "SetMonsterHexesForAct", 2);

	/// <summary>多人幕掷骰：房主发送 / 客户端接收；火堆诅咒随幕同步敌方 169 采用的房主开关。</summary>
	internal static MethodInfo? SendHostActRoll { get; } = FindMethodByArity(SelectionCoordinator, "SendHostActRoll", 6);

	internal static MethodInfo? ReceiveHostActRoll { get; } = FindMethodByArity(SelectionCoordinator, "ReceiveHostActRoll", 7);

	/// <summary>幕掷骰 Index 载荷的编码/解码；火堆诅咒把敌方 169 开关追加到同一载荷尾部（round251）。</summary>
	internal static MethodInfo? CreateActRollMethod { get; } = FindMethodByArity(ChoiceCodec, "CreateActRoll", 7);

	/// <summary>只认 8 参重载（含 out HextechRunConfigurationSnapshot）：ReceiveHostActRoll 用的就是它。</summary>
	internal static MethodInfo? TryDecodeActRollMethod { get; } = FindMethodByArity(ChoiceCodec, "TryDecodeActRoll", 8);

	// 欧洛巴斯之触对“真正初始遗物”的判断（上游 TouchOfOrobasStarterHooks）；手摇鼓兼容补丁用。
	private static readonly Type? OrobasStarterHooks = FindType("TouchOfOrobasStarterHooks");
	internal static MethodInfo? IsHextechCustomStarterRelic { get; } = FindMethod(OrobasStarterHooks, "IsHextechCustomStarterRelic", typeof(RelicModel));
	internal static MethodInfo? FindCharacterStarterRelic { get; } = FindMethod(OrobasStarterHooks, "FindCharacterStarterRelic", typeof(Player));

	internal static MethodInfo? GetMonsterHexRarity { get; } = FindMethodByArity(MonsterHexCatalog, "GetMonsterHexRarity", 1);

	/// <summary>敌方海克斯编号到展示遗物类型的对应，含内置与外部登记。</summary>
	internal static IEnumerable<(int Kind, Type DisplayRelic)> GetEnemyHexDisplayRelics()
	{
		if (MonsterHexMetadata?.GetValue(null) is not { } metadata || IconRelicTypes?.GetValue(metadata) is not IDictionary displayRelics)
		{
			yield break;
		}

		foreach (DictionaryEntry entry in displayRelics)
		{
			yield return (Convert.ToInt32(entry.Key), (Type)entry.Value!);
		}
	}

	/// <summary>本局当前生效的敌方海克斯编号；本局没有启用海克斯时为空。</summary>
	internal static IEnumerable<int> GetActiveEnemyHexes(IRunState? runState)
	{
		return FindModifier?.Invoke(runState) is { } modifier ? ReadKinds(GetActiveMonsterHexes?.Invoke(modifier, null)) : [];
	}

	private static readonly Type? MonsterHexKind = FindType("MonsterHexKind");

	/// <summary>本体内置的某个敌方海克斯当前是否生效，<paramref name="kindName"/> 是 <c>MonsterHexKind</c> 的成员名。</summary>
	internal static bool IsBuiltInEnemyHexActive(IRunState? runState, string kindName)
	{
		return MonsterHexKind != null
			&& Enum.TryParse(MonsterHexKind, kindName, out object? kind)
			&& GetActiveEnemyHexes(runState).Contains(Convert.ToInt32(kind));
	}

	internal static IEnumerable<int> GetEnemyHexesForAct(object modifier, int actIndex)
	{
		return ReadKinds(GetMonsterHexesForAct?.Invoke(modifier, [actIndex]));
	}

	internal static IEnumerable<int> GetEnemyHexesBeforeAct(object modifier, int actIndex)
	{
		return ReadKinds(GetActiveMonsterHexesBeforeAct?.Invoke(modifier, [actIndex]));
	}

	private static IEnumerable<int> ReadKinds(object? kinds)
	{
		return kinds is IEnumerable values ? values.Cast<object>().Select(Convert.ToInt32) : [];
	}

	// ---- 选择流程与界面 ----

	/// <summary>一幕的海克斯选择全部落定时调用；只作补丁目标，参数依次为会话、修饰器、幕次、最终敌方海克斯。</summary>
	internal static MethodInfo? CompleteStage { get; } = FindMethodByArity(SelectionCoordinator, "CompleteStageAsync", 4);

	private static readonly PropertyInfo? StageSessionRun = FindProperty(
		SelectionCoordinator?.GetNestedType("StageSelectionSession", BindingFlags.Public | BindingFlags.NonPublic), "Run");

	internal static RunState? GetStageSessionRun(object? session)
	{
		return session == null ? null : StageSessionRun?.GetValue(session) as RunState;
	}

	private static readonly MethodInfo? CreateSelectionScreen = SelectionCoordinator?
		.GetMethod("CreateRuneSelectionScreenAsync", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
	private static readonly MethodInfo? RelicsSelected = FindMethod(SelectionScreen, "RelicsSelected", typeof(bool));
	private static readonly FieldInfo? SelfPickConfirmLabel = FindField(SelectionScreen, "_selfPickConfirmLabel");

	/// <summary>打开本体的自选界面，玩家可以从 <paramref name="pool"/> 里任选一个。不可用时返回 null。</summary>
	internal static async Task<Control?> OpenSelfPickScreenAsync(IReadOnlyList<RelicModel> initialOptions, IReadOnlyList<RelicModel> pool)
	{
		if (CreateSelectionScreen == null || RelicsSelected == null)
		{
			return null;
		}

		// 参数较多且会增加，按名字给需要的几项，其余用默认值。
		object?[] arguments = CreateSelectionScreen.GetParameters()
			.Select(parameter => parameter.Name switch
			{
				"relics" => initialOptions,
				"selfPickPool" => pool,
				"playerRuneRerollLimit" => UnlimitedRerolls,
				_ => parameter.HasDefaultValue ? parameter.DefaultValue : null
			})
			.ToArray();
		Task task = (Task)CreateSelectionScreen.Invoke(null, arguments)!;
		await task;
		return task.GetType().GetProperty(nameof(Task<object>.Result))?.GetValue(task) as Control;
	}

	/// <summary>等待玩家在选择界面里做出选择。</summary>
	internal static Task<IEnumerable<RelicModel>> AwaitSelectedRelicsAsync(Control screen)
	{
		return (Task<IEnumerable<RelicModel>>)RelicsSelected!.Invoke(screen, [true])!;
	}

	internal static MegaLabel? GetSelfPickConfirmLabel(Control screen) => SelfPickConfirmLabel?.GetValue(screen) as MegaLabel;

	internal static MethodInfo? CreateCardButton { get; } = FindMethod(SelectionScreen, "CreateCardButton", typeof(RelicModel), typeof(int));

	internal static MethodInfo? AddEnemyPreviewTextColumn { get; } = FindMethodByArity(SelectionScreen, "AddEnemyPreviewTextColumn", 3);

	internal static MethodInfo? CreateRarityPillFromKey { get; } = FindMethod(SelectionScreen, "CreateRarityPill", typeof(string));

	internal static MethodInfo? CreateConfigRuneNameLabel { get; } = FindMethod(FindType("HextechRuneConfigMenuHooks"), "CreateRuneNameLabel", typeof(string));

	private static readonly MethodInfo? SelectSyncedRelic = FindMethodByArity(SyncedRelicChoice, "SelectAsync", 6);
	private static readonly object? RelicOptionChoice = FindField(SyncedRelicChoice, "RelicOption")?.GetValue(null);

	/// <summary>
	/// 联机同步的遗物多选一：选择者本机执行 <paramref name="selectLocally"/>，其他端等待同一个下标。单人时直接执行本机选择。
	/// 一次最多同步 64 个候选。不可用时返回 null。
	/// </summary>
	internal static Task<RelicModel?>? SelectSyncedRelicAsync(Player player, IReadOnlyList<RelicModel> options, string context, Func<Task<RelicModel?>> selectLocally)
	{
		return SelectSyncedRelic == null || RelicOptionChoice == null
			? null
			: (Task<RelicModel?>)SelectSyncedRelic.Invoke(null, [RelicOptionChoice, player, options, context, true, selectLocally])!;
	}

	// ---- 灼烧 ----

	private static readonly PropertyInfo? BurnIsResolvingDamage = PackReflection.Property(typeof(HextechBurnPower), "IsResolvingDamage");

	/// <summary>当前伤害是否来自灼烧结算。</summary>
	internal static bool IsResolvingBurnDamage => BurnIsResolvingDamage?.GetValue(null) is true;

	private static Type? FindType(string name)
	{
		Type? type = Base.GetType($"HextechRunes.{name}", throwOnError: false);
		if (type == null)
		{
			PackReflection.ReportMissing($"HextechRunes.{name}");
		}

		return type;
	}

	// 类型本身缺失时已经登记过一次，不再逐个成员重复登记。
	private static MethodInfo? FindMethod(Type? type, string name, params Type[] parameterTypes)
	{
		return type == null ? null : PackReflection.Method(type, name, parameterTypes);
	}

	private static MethodInfo? FindMethodByArity(Type? type, string name, int parameterCount)
	{
		return type == null ? null : PackReflection.MethodByArity(type, name, parameterCount);
	}

	private static PropertyInfo? FindProperty(Type? type, string name)
	{
		return type == null ? null : PackReflection.Property(type, name);
	}

	// ---- 每幕海克斯数量上限 36（拓展包补丁，不改本体源码） ----

	private static readonly Type? RuneConfigurationType = FindType("HextechRuneConfiguration");
	internal static MethodInfo? ClampActHexCount { get; } = FindMethod(RuneConfigurationType, "ClampActHexCount", typeof(int));

	internal static MethodInfo? EnemyComputeReservedColumns { get; } = FindEnemyComputeReservedColumns();
	internal static MethodInfo? EnemyCollapseShow { get; } = FindEnemyCollapseShow();
	internal static MethodInfo? EnemyRefreshInternal { get; } = FindEnemyRefreshInternal();

	private static MethodInfo? FindEnemyComputeReservedColumns()
	{
		Type? kind = FindType("MonsterHexKind");
		Type? modifier = FindType("HextechMayhemModifier");
		if (kind == null || modifier == null) return null;
		Type rows = typeof(IReadOnlyList<>).MakeGenericType(typeof(IReadOnlyList<>).MakeGenericType(kind));
		return FindMethod(FindType("HextechEnemyUi"), "ComputeReservedColumns", modifier, rows);
	}

	private static MethodInfo? FindEnemyRefreshInternal()
	{
		Type? modifier = FindType("HextechMayhemModifier");
		return modifier == null ? null : FindMethod(FindType("HextechEnemyUi"), "RefreshInternal", modifier);
	}

	private static MethodInfo? FindEnemyCollapseShow()
	{
		Type? kind = FindType("MonsterHexKind");
		if (kind == null) return null;
		Type rows = typeof(IReadOnlyList<>).MakeGenericType(typeof(IReadOnlyList<>).MakeGenericType(kind));
		return FindMethod(FindType("HextechEnemyHexCollapseView"), "Show", rows, typeof(int));
	}

	internal static int GetActiveMonsterHexCount(object modifier)
	{
		if (GetActiveMonsterHexes?.Invoke(modifier, null) is not System.Collections.IEnumerable list) return 0;
		int count = 0;
		foreach (object _ in list) count++;
		return count;
	}

	private static readonly Type? UiPreferencesType = FindType("HextechUiPreferences");
	private static readonly PropertyInfo? UiPreferencesConfig = FindProperty(UiPreferencesType, "Config");

	internal static bool? GetCollapseEnemyHexesPreference()
	{
		object? config = UiPreferencesConfig?.GetValue(null);
		PropertyInfo? property = config?.GetType().GetProperty("CollapseEnemyHexes", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		return property?.GetValue(config) as bool?;
	}

	// 只改内存里的 UI 偏好，不写盘（auto-collapse 是临时展示策略，不改玩家保存的设置）。
	internal static bool SetCollapseEnemyHexesPreference(bool value)
	{
		object? config = UiPreferencesConfig?.GetValue(null);
		PropertyInfo? property = config?.GetType().GetProperty("CollapseEnemyHexes", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (property?.CanWrite != true) return false;
		property.SetValue(config, value);
		return true;
	}

	// ---- 配置快照（用于「敌方孤注一掷」「冥想」默认禁用的一次性迁移） ----

	private static readonly Type? RunConfigurationSnapshotType = FindType("HextechRunConfigurationSnapshot");
	private static readonly MethodInfo? RuneConfigurationGetSnapshot = FindMethod(RuneConfigurationType, "GetSnapshot");
	private static readonly MethodInfo? RuneConfigurationSaveSnapshot = RunConfigurationSnapshotType == null
		? null
		: FindMethod(RuneConfigurationType, "SaveSnapshot", RunConfigurationSnapshotType);

	internal static object? GetRuneConfigurationSnapshot() => RuneConfigurationGetSnapshot?.Invoke(null, null);

	internal static bool SaveRuneConfigurationSnapshot(object snapshot)
	{
		if (RuneConfigurationSaveSnapshot == null) return false;
		RuneConfigurationSaveSnapshot.Invoke(null, [snapshot]);
		return true;
	}

	// ---- 死亡证明（010）与上游选择记录的兼容（round235） ----

	private static readonly MethodInfo? InFlightStageSelection = FindMethod(SelectionCoordinator, "GetInFlightStageSelection", typeof(RunState));
	private static readonly PropertyInfo? SavedTelemetryChoicesJson = FindProperty(MayhemModifier, "SavedTelemetryChoicesJson");

	/// <summary>本体的 ChoiceHistory 读写绑定是否齐全（启动摘要会列出缺失成员）。</summary>
	internal static bool DeathCertificateChoiceBindingAvailable => InFlightStageSelection != null && SavedTelemetryChoicesJson != null;

	/// <summary>本机当前是否处于本体的“本幕海克斯选择”流程中（三选一/重随/自选/联机选择都算）。</summary>
	internal static bool IsStageSelectionInFlight(RunState runState)
	{
		try
		{
			return InFlightStageSelection?.Invoke(null, [runState]) is Task { IsCompleted: false };
		}
		catch (Exception ex)
		{
			PackLog.Warn("DeathCertificate", $"in-flight stage selection probe failed: {ex.GetType().Name}: {ex.Message}");
			return false;
		}
	}

	/// <summary>
	/// 死亡证明（010）在本幕选择中移除自己并发放 <paramref name="pickedEntry"/> 后，
	/// 把上游已写入的固定选择记录从 010 改为实际获得的 B（并把 B 补进 options）。
	/// 只在本幕选择进行中、且确实存在 selected=010 的记录时改写；GM/事件等非选择流程返回 false。
	/// </summary>
	internal static bool TryRewriteDeathCertificateChoice(RunState runState, Player owner, string pickedEntry)
	{
		if (SavedTelemetryChoicesJson == null || !IsStageSelectionInFlight(runState))
		{
			return false;
		}

		int playerSlot = 0;
		for (int i = 0; i < runState.Players.Count; i++)
		{
			if (ReferenceEquals(runState.Players[i], owner))
			{
				playerSlot = i;
				break;
			}
		}

		try
		{
			object? modifier = GetMayhemModifier(runState);
			if (modifier == null || SavedTelemetryChoicesJson.GetValue(modifier) is not string json)
			{
				return false;
			}

			if (!DeathCertificateChoiceRules.TryRewriteSelectedChoice(
				json,
				runState.CurrentActIndex,
				playerSlot,
				DeathCertificateChoiceRules.RuneEntry,
				pickedEntry,
				out string updated))
			{
				return false;
			}

			SavedTelemetryChoicesJson.SetValue(modifier, updated);
			PackLog.Info("DeathCertificate", $"rune choice record updated: act={runState.CurrentActIndex} slot={playerSlot} 010->{pickedEntry}");
			return true;
		}
		catch (Exception ex)
		{
			PackLog.Warn("DeathCertificate", $"rune choice record update failed: {ex.GetType().Name}: {ex.Message}");
			return false;
		}
	}

	private static FieldInfo? FindField(Type? type, string name)
	{
		return type == null ? null : PackReflection.Field(type, name);
	}

	private static TDelegate? Bind<TDelegate>(Type? type, string name) where TDelegate : Delegate
	{
		Type[] parameterTypes = typeof(TDelegate).GetMethod("Invoke")!.GetParameters()
			.Select(static parameter => parameter.ParameterType)
			.ToArray();
		return FindMethod(type, name, parameterTypes)?.CreateDelegate<TDelegate>();
	}
	/// <summary>
	/// 让被「接续/复活」拉起来的普通怪物从死亡动画回到待机：多数怪物没有原版 Revive 触发，
	/// 给它的 CreatureAnimator 临时挂一个 Revive → idle_loop 的任意状态，再由 CreatureCmd.Heal→StartReviveAnim 播放。
	/// </summary>
	internal static void EnsureCreatureReviveAnimation(Creature creature)
	{
		try
		{
			if (creature.GetCreatureNode() is not MegaCrit.Sts2.Core.Nodes.Combat.NCreature node)
			{
				return;
			}

			if (AccessTools.Field(typeof(MegaCrit.Sts2.Core.Nodes.Combat.NCreature), "_spineAnimator")?.GetValue(node)
				is not MegaCrit.Sts2.Core.Animation.CreatureAnimator animator)
			{
				return;
			}

			if (!animator.HasTrigger("Revive"))
			{
				animator.AddAnyState("Revive", new MegaCrit.Sts2.Core.Animation.AnimState("idle_loop", isLooping: true));
			}
		}
		catch (Exception ex)
		{
			PackLog.Warn("HextechInternals", $"EnsureCreatureReviveAnimation failed: {ex.GetType().Name}: {ex.Message}");
		}
	}
}
