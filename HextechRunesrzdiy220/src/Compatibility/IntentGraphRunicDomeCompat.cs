using System.Collections;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace HextechRunesrzdiy220;

/// <summary>符文圆顶 × 意图状态机（Intent Graph）兼容的纯规则。</summary>
internal static class IntentGraphRunicDomeRules
{
	internal static bool ShouldSuppress(bool compatibilityEnabled, bool runicDomeActive)
	{
		return compatibilityEnabled && runicDomeActive;
	}
}

/// <summary>
/// 符文圆顶 × 意图状态机（Intent Graph，id intentgraph2，1.8.x）可选兼容：
/// 当杂项开关「符文圆顶是否启用意图状态机兼容」开启且本机玩家（或敌方 167）处于符文圆顶效果时，
/// 拦截 <c>IntentGraph2.Utils.IntentGraphHost.Create(NCreature)</c> 并不展示/移除已经创建的意图面板；
/// 开关默认关闭，关闭时本类完全不干预 Intent Graph 的正常显示。
/// </summary>
/// <remarks>
/// <para>Intent Graph 是外部模组，不能被本工程编译期引用；这里在运行时按类型名 <c>IntentGraph2.Utils.IntentGraphHost</c>
/// 查找（程序集名 <c>intentgraph2core</c>），用动态 Harmony 补丁挂到其静态入口 <c>Create(NCreature)</c> 上。
/// 若本模组先于 Intent Graph 载入，则订阅 <see cref="AppDomain.AssemblyLoad"/>，等其核心程序集载入后再挂补丁。</para>
/// <para>补丁始终只检查运行时设置：开关关闭时直接放行；开启后，只有符文圆顶生效时才抑制。
/// 已有关联的面板（例如控制台在符文圆顶获得前已经打开、或开关刚打开）在 <c>DismissAllInstalled()</c> 时移除；
/// 118 的获取/移除与每次意图刷新都会触发清理。外部模组未安装或内部成员改名时只记一次日志，不影响游戏与其它功能。</para>
/// </remarks>
internal static class IntentGraphRunicDomeCompat
{
	private const string LogTag = "IntentGraphCompat";
	private const string HostTypeName = "IntentGraph2.Utils.IntentGraphHost";
	private static readonly object Gate = new();
	private static Harmony? _harmony;
	private static Type? _hostType;
	private static MethodInfo? _createMethod;
	private static MethodInfo? _removeMethod;
	private static FieldInfo? _panelsField;
	private static bool _installed;
	private static bool _subscribed;
	private static int _warned;

	internal static bool IsInstalled => _installed;

	/// <summary>当前是否应隐藏意图状态机：兼容开关已开且本机处于符文圆顶效果。</summary>
	internal static bool IsSuppressing()
	{
		// 默认关闭时直接返回：不在 Intent Graph 每次创建/悬停时读取对局与遗物状态，避免在与节点生命周期相关的调用里做额外工作。
		if (!FireCurseSettings.RunicDomeIntentGraphEnabled)
		{
			return false;
		}

		return IntentGraphRunicDomeRules.ShouldSuppress(true, RzdiyHex118Rune.IsHiddenForLocalPlayer());
	}

	/// <summary>由 PackPatcher 的动态补丁入口调用；Intent Graph 尚未载入时只登记等待，不视作失败。</summary>
	internal static void Install(Harmony harmony)
	{
		lock (Gate)
		{
			_harmony = harmony;
			if (TryInstallLocked())
			{
				return;
			}

			if (!_subscribed)
			{
				_subscribed = true;
				AppDomain.CurrentDomain.AssemblyLoad += OnAssemblyLoad;
			}

			PackLog.Info(LogTag, "Intent Graph (意图状态机) 尚未载入；兼容补丁已待命，载入 intentgraph2core 后自动接入。");
		}
	}

	private static void OnAssemblyLoad(object? sender, AssemblyLoadEventArgs args)
	{
		string? name = args.LoadedAssembly.GetName().Name;
		if (name == null || !name.StartsWith("intentgraph2", StringComparison.OrdinalIgnoreCase))
		{
			return;
		}

		lock (Gate)
		{
			if (_installed || _harmony == null)
			{
				return;
			}

			TryInstallLocked();
		}
	}

	private static bool TryInstallLocked()
	{
		if (_installed)
		{
			return true;
		}

		if (_harmony == null)
		{
			return false;
		}

		Type? hostType = FindHostType();
		if (hostType == null)
		{
			return false;
		}

		MethodInfo? create = hostType.GetMethod("Create", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, [typeof(NCreature)], null);
		if (create == null)
		{
			WarnOnce("IntentGraphHost.Create(NCreature) 未找到；兼容补丁跳过。");
			return false;
		}

		MethodInfo? prefix = typeof(IntentGraphRunicDomeCompat).GetMethod(nameof(CreatePrefix), BindingFlags.Static | BindingFlags.NonPublic);
		MethodInfo? postfix = typeof(IntentGraphRunicDomeCompat).GetMethod(nameof(CreatePostfix), BindingFlags.Static | BindingFlags.NonPublic);
		if (prefix == null || postfix == null)
		{
			WarnOnce("Intent Graph 兼容方法缺失；兼容补丁跳过。");
			return false;
		}

		try
		{
			_harmony.Patch(create, prefix: new HarmonyMethod(prefix), postfix: new HarmonyMethod(postfix));
		}
		catch (Exception ex)
		{
			WarnOnce($"挂接 IntentGraphHost.Create 失败：{ex.GetType().Name}: {ex.Message}");
			return false;
		}

		_hostType = hostType;
		_createMethod = create;
		_removeMethod = hostType.GetMethod("Remove", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, [typeof(NCreature)], null);
		_panelsField = hostType.GetField("availableIntentGraphs", BindingFlags.Static | BindingFlags.NonPublic);
		_installed = true;
		PackLog.Info(LogTag, $"已接入 Intent Graph：{hostType.FullName}.{create.Name}(NCreature)（默认仅在兼容开关开启且符文圆顶生效时抑制）。");
		return true;
	}

	private static Type? FindHostType()
	{
		foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
		{
			try
			{
				Type? type = assembly.GetType(HostTypeName, throwOnError: false);
				if (type != null)
				{
					return type;
				}
			}
			catch
			{
				// 某些动态程序集无法反射；继续扫描其它程序集。
			}
		}

		return null;
	}

	/// <summary>Intent Graph 每次要创建/刷新某敌人的意图面板前，若应隐藏则直接拦截并移除旧面板。</summary>
	private static bool CreatePrefix(NCreature nCreature)
	{
		if (!IsSuppressing())
		{
			return true;
		}

		RemovePanelFor(nCreature);
		return false;
	}

	/// <summary>若其它前缀或时序让原 Create 仍执行，后缀再移除一次，确保面板不可见。</summary>
	private static void CreatePostfix(NCreature nCreature)
	{
		if (IsSuppressing())
		{
			RemovePanelFor(nCreature);
		}
	}

	private static void RemovePanelFor(NCreature? nCreature)
	{
		if (nCreature == null || _removeMethod == null)
		{
			return;
		}

		try
		{
			_removeMethod.Invoke(null, [nCreature]);
		}
		catch (Exception ex)
		{
			WarnOnce($"移除 Intent Graph 面板失败：{ex.GetType().Name}: {ex.Message}");
		}
	}

	/// <summary>移除当前所有已登记的 Intent Graph 面板；仅在兼容开关开启且符文圆顶生效时执行。</summary>
	internal static void DismissAllInstalled()
	{
		if (!IsSuppressing())
		{
			return;
		}

		lock (Gate)
		{
			if (!_installed || _removeMethod == null || _panelsField?.GetValue(null) is not IDictionary panels)
			{
				return;
			}

			List<object> owners = [];
			try
			{
				foreach (DictionaryEntry entry in panels)
				{
					owners.Add(entry.Key);
				}
			}
			catch (Exception ex)
			{
				WarnOnce($"读取 Intent Graph 面板表失败：{ex.GetType().Name}: {ex.Message}");
				return;
			}

			foreach (object owner in owners)
			{
				try
				{
					_removeMethod.Invoke(null, [owner]);
				}
				catch (Exception ex)
				{
					WarnOnce($"清理 Intent Graph 面板失败：{ex.GetType().Name}: {ex.Message}");
				}
			}
		}
	}

	private static void WarnOnce(string message)
	{
		if (Interlocked.Exchange(ref _warned, 1) == 0)
		{
			PackLog.Warn(LogTag, message);
		}
	}
}

[PackPatch("shared.intent-graph.runic-dome", "符文圆顶：意图状态机兼容", Hexes = [typeof(RzdiyHex118Rune)], Optional = true)]
internal static class IntentGraphRunicDomeCompatPatch
{
	private static void Apply(Harmony harmony)
	{
		IntentGraphRunicDomeCompat.Install(harmony);
	}
}
