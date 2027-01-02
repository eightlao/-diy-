using MegaCrit.Sts2.Core.Modding;

namespace HextechRunesrzdiy220;

/// <summary>模组入口，只做编排：等待本体 → 登记内容 → 应用补丁 → 启动摘要。</summary>
[ModInitializer(nameof(Initialize))]
public static class ModEntry
{
	private const string PrerequisiteAssemblyName = "HextechRunes";
	private const string HarmonyId = "Natsuki.HextechRunesrzdiy220";
	private const string LogTag = "Init";
	private const int RequiredApiVersion = 3;

	private static readonly object InitializeLock = new();
	private static bool _initializationAttempted;
	private static bool _waitingForPrerequisite;

	public static void Initialize()
	{
		lock (InitializeLock)
		{
			if (_initializationAttempted)
			{
				PackLog.Info(LogTag, "Initialization already attempted; skipping duplicate call.");
				return;
			}

			if (IsPrerequisiteLoaded())
			{
				RegisterAll();
				return;
			}

			// 本体可能晚于拓展包载入：等它的程序集出现再登记，但必须赶在模型登记窗口关闭之前。
			if (!_waitingForPrerequisite)
			{
				_waitingForPrerequisite = true;
				PackLog.Info(LogTag, "HextechRunes is not loaded yet; registration is deferred until it loads.");
				AppDomain.CurrentDomain.AssemblyLoad += OnAssemblyLoad;
			}
		}
	}

	private static void OnAssemblyLoad(object? sender, AssemblyLoadEventArgs args)
	{
		if (args.LoadedAssembly.GetName().Name != PrerequisiteAssemblyName)
		{
			return;
		}

		lock (InitializeLock)
		{
			AppDomain.CurrentDomain.AssemblyLoad -= OnAssemblyLoad;
			_waitingForPrerequisite = false;

			// ModManager.State 在全部模组初始化完之后才离开 None；此后模型与存档字段布局已冻结，不能再登记。
			if (ModManager.State != ModManagerState.None)
			{
				PackLog.Error(LogTag, "HextechRunes was loaded after the model registration window closed; no content was registered.");
				return;
			}

			RegisterAll();
		}
	}

	private static void RegisterAll()
	{
		if (_initializationAttempted)
		{
			return;
		}

		_initializationAttempted = true;
		if (HextechRunesInterop.ApiVersion < RequiredApiVersion)
		{
			PackLog.Error(LogTag, $"HextechRunes API {RequiredApiVersion} or newer is required, found {HextechRunesInterop.ApiVersion}; no content was registered.");
			return;
		}

		// 登记不是事务：个别条目失败时其余内容已经入池，因此补丁照常应用，避免抽得到却没有效果。
		int failures = PackCatalog.RegisterAll();
		Harmony harmony = new(HarmonyId);
		failures += PackPatcher.ApplyAll(harmony, typeof(ModEntry).Assembly);
		PackPatcher.LogSummary(harmony);
		HextechGambitDefaultDisable.ApplyOnce();
		HextechMeditationDefaultDisable.ApplyOnce();
		LoadoutCompatAdvisory.LogIfLoaded();

		if (failures == 0)
		{
			PackLog.Info(LogTag, $"Loaded for Slay the Spire 2 {ModInfo.TargetGameVersion}.");
		}
		else
		{
			PackLog.Error(LogTag, $"Loaded with {failures} failure(s); see the entries above.");
		}
	}

	private static bool IsPrerequisiteLoaded()
	{
		return AppDomain.CurrentDomain.GetAssemblies()
			.Any(static assembly => assembly.GetName().Name == PrerequisiteAssemblyName);
	}
}
