using System.Reflection;
using HextechRunes;
using MegaCrit.Sts2.Core.Modding;

namespace HextechRunesrzdiy180;

[ModInitializer(nameof(Initialize))]
public static class ModEntry
{
	private const string PrerequisiteAssemblyName = "HextechRunes";
	private static readonly object InitializeLock = new();
	private static bool _initializationAttempted;
	private static bool _waitingForPrerequisite;

	public static void Initialize()
	{
		lock (InitializeLock)
		{
			if (_initializationAttempted)
			{
				PackLog.Info("Init", "Initialization already attempted; skipping duplicate call.");
				return;
			}

			if (IsHextechRunesAssemblyPresent())
			{
				RegisterAll();
				return;
			}

			if (!_waitingForPrerequisite)
			{
				_waitingForPrerequisite = true;
				PackLog.Info("Init", "HextechRunes assembly not loaded yet; deferring registration until it loads.");
				AppDomain.CurrentDomain.AssemblyLoad += OnAssemblyLoad;
			}
		}
	}

	private static void OnAssemblyLoad(object? sender, AssemblyLoadEventArgs args)
	{
		if (!string.Equals(args.LoadedAssembly.GetName().Name, PrerequisiteAssemblyName, StringComparison.Ordinal))
		{
			return;
		}

		lock (InitializeLock)
		{
			AppDomain.CurrentDomain.AssemblyLoad -= OnAssemblyLoad;
			_waitingForPrerequisite = false;
			if (ModManager.State != ModManagerState.None)
			{
				PackLog.Warn("Init", "HextechRunes loaded too late (model registration window closed); expansion content was not registered.");
				return;
			}

			RegisterAll();
		}
	}


	private static void RegisterAll()
	{
		if (_initializationAttempted) return;
		_initializationAttempted = true;
		if (HextechRunesInterop.ApiVersion < 3)
		{
			PackLog.Error("Init", $"此拓展包需要 HextechRunes API ≥ 3（官方 HextechRunes 0.10.2+，推荐 0.11.0/0.115.0 变体）；当前 ApiVersion={HextechRunesInterop.ApiVersion}，跳过注册。");
			return;
		}
		int failures = ExpansionCatalog.RegisterAll();
		failures += RzdiyBatchCatalog.RegisterAll();
		failures += RzdiyBatchEnemyCatalog.RegisterAll();
		try
		{
			Harmony harmony = new("Natsuki.HextechRunesrzdiy180");
			int appliedPatches = 0;
			foreach (Type patchType in typeof(ModEntry).Assembly.GetTypes())
			{
				if (patchType.GetCustomAttributes(typeof(HarmonyPatch), inherit: false).Length == 0) continue;
				try
				{
					harmony.CreateClassProcessor(patchType).Patch();
					appliedPatches++;
				}
				catch (Exception ex)
				{
					failures++;
					PackLog.Error("Init", $"Harmony patch {patchType.FullName} failed: {ex.GetType().Name}: {ex.Message}");
				}
			}
			// round126：按用户反馈「感染棱柱看不到效果」，联机专属 4 枚不再从配置菜单/图鉴/检视列表隐藏；
			// 选池与发放仍由各自 IsAvailableForPlayer=>IsNetworkMultiplayer() 拦住（单机仍不可选）。
			PackBottledStormTitleFitter.Apply(harmony);
			PackEnemyHexRarityDisplayFix.Apply(harmony);
			PackEnemyHexPowerHoverFix.Apply(harmony);
			PackMapRuneRefreshPatch.Apply(harmony);
			PackCrossCharacterEffectGuardPatch.Apply(harmony);
			PackLog.Info("Init", $"Applied {appliedPatches} HextechRunesrzdiy180 Harmony patch class(es).");
		}
		catch (Exception ex)
		{
			failures++;
			PackLog.Error("Init", $"Harmony patching setup failed: {ex}");
		}
		if (failures == 0)
		{
			PackLog.Info("Init", "Loaded and registered HextechRunesrzdiy180 content.");
		}
		else
		{
			PackLog.Warn("Init", $"Expansion content registered with {failures} failure(s). See registration log above.");
		}
	}

	private static bool IsHextechRunesAssemblyPresent()
	{
		return AppDomain.CurrentDomain.GetAssemblies()
			.Any(assembly => string.Equals(assembly.GetName().Name, PrerequisiteAssemblyName, StringComparison.Ordinal));
	}
}
