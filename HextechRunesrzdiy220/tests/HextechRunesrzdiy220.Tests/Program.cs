using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using HextechRunesrzdiy220;

namespace HextechRunesrzdiy220.Tests;

/// <summary>
/// 不启动游戏，在普通进程里执行模组入口：登记内容、应用全部补丁，再与 snapshots/ 里的清单比较。
/// 只能证明装载成功、身份没变，不能代替实机、联机和存档验证。
/// </summary>
/// <remarks>带 <c>--update</c> 运行会用当前结果改写清单，改写前先弄清每一行差异。</remarks>
internal static class Program
{
	/// <summary>「尖端发明家」照这些遗物数满时的效果补发，它没有补丁可以声明 <c>CopiesVanillaLogic</c>，只能在这里列出。</summary>
	private static readonly Type[] CopiedCounterRelics =
	[
		typeof(BookOfFiveRings), typeof(BrilliantScarf), typeof(FakeHappyFlower), typeof(FishingRod), typeof(HappyFlower), typeof(IronClub),
		typeof(JossPaper), typeof(Kunai), typeof(Kusarigama), typeof(LastingCandy), typeof(LetterOpener), typeof(Metronome),
		typeof(Nunchaku), typeof(OrnamentalFan), typeof(PaelsWing), typeof(PenNib), typeof(Pendulum), typeof(PollinousCore),
		typeof(Shuriken), typeof(SwordOfStone), typeof(ToyBox), typeof(TuningFork)
	];

	private static readonly List<string> StartupProblems = [];

	private static int Main(string[] args)
	{
		RedirectGameLog();

		// 拓展包看到本体的程序集已加载才会登记，游戏里由模组加载器保证先后。
		Assembly.Load("HextechRunes");
		ModEntry.Initialize();

		bool update = args.Contains("--update");
		List<string> problems = [.. StartupProblems];
		problems.AddRange(CheckPureHelpers());
		problems.AddRange(Compare("models.txt", DescribeModels(), "模型 ID 或存档字段变了：旧存档读不出对应内容，也不能与旧版联机", update));
		problems.AddRange(Compare("patches.txt", DescribePatches(), "补丁的目标、种类或先后变了", update));
		problems.AddRange(Compare("vanilla_methods.txt", DescribeReplacedMethods(), "被替换或照抄的原版方法变了：逐条对照原版后再更新", update));

		problems.ForEach(Console.Error.WriteLine);
		Console.WriteLine(problems.Count == 0 ? "通过。" : $"未通过：{problems.Count} 处。");
		return problems.Count == 0 ? 0 : 1;
	}

	/// <summary>原版日志会调用 Godot 原生层，在普通进程里会崩溃，改为输出到控制台并收集警告和错误。</summary>
	private static void RedirectGameLog()
	{
		Harmony harmony = new("HextechRunesrzdiy220.Tests");
		HarmonyMethod prefix = new(typeof(Program), nameof(CaptureLog));
		foreach (MethodInfo method in typeof(Log).GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.DeclaredOnly))
		{
			if (method.ReturnType == typeof(void) && method.GetParameters().Any(static parameter => parameter.ParameterType == typeof(string)))
			{
				harmony.Patch(method, prefix);
			}
		}
	}

	private static bool CaptureLog(object[] __args, MethodBase __originalMethod)
	{
		string line = $"[{__originalMethod.Name}] {string.Join(' ', __args.OfType<string>())}";
		if (__originalMethod.Name is nameof(Log.Warn) or nameof(Log.Error) && line.Contains(ModInfo.Id, StringComparison.Ordinal))
		{
			StartupProblems.Add(line);
		}

		return false;
	}

	private static IEnumerable<string> DescribeModels()
	{
		IEnumerable<Type> models = typeof(ModEntry).Assembly.GetTypes()
			.Where(static type => !type.IsAbstract && typeof(AbstractModel).IsAssignableFrom(type))
			.OrderBy(static type => type.Name, StringComparer.Ordinal);
		foreach (Type model in models)
		{
			yield return ModelDb.GetId(model).ToString();
			IEnumerable<PropertyInfo> properties = model
				.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
				.OrderBy(static property => property.Name, StringComparer.Ordinal);
			foreach (PropertyInfo property in properties)
			{
				CustomAttributeData? saved = property.GetCustomAttributesData()
					.FirstOrDefault(static attribute => attribute.AttributeType.Name == "SavedPropertyAttribute");
				if (saved != null)
				{
					object? condition = saved.ConstructorArguments.Select(static argument => argument.Value).FirstOrDefault();
					yield return $"  {property.PropertyType.Name} {property.Name} {condition ?? "default"}";
				}
			}
		}
	}

	private static IEnumerable<string> DescribePatches()
	{
		return GetPackPatches()
			.Select(static entry => $"{entry.Id} | {entry.Kind} {entry.Patch.priority} | {Describe(entry.Target)}"
				+ DescribeOrder("before", entry.Patch.before)
				+ DescribeOrder("after", entry.Patch.after))
			.Order(StringComparer.Ordinal);
	}

	private static string DescribeOrder(string relation, string[] owners)
	{
		return owners.Length == 0 ? string.Empty : $" | {relation} {string.Join(", ", owners)}";
	}

	/// <summary>能跳过原方法的前缀，以及声明照抄原版步骤的补丁，记录其目标的指纹；异步方法连同状态机一起冻结。</summary>
	private static IEnumerable<string> DescribeReplacedMethods()
	{
		// 用本体的指纹算法：各平台的 sts2.dll 元数据编号不同，直接哈希 IL 字节会在别的平台误报。
		Type guard = AccessTools.TypeByName("HextechRunes.HextechVanillaCopyGuard");
		var computeHash = AccessTools.Method(guard, "ComputeIlHash").CreateDelegate<Func<MethodBase, string?>>();
		var withAsyncBody = AccessTools.Method(guard, "WithAsyncBody").CreateDelegate<Func<MethodBase, IEnumerable<MethodBase>>>();
		return GetPackPatches()
			.Where(static entry => entry.CopiesVanillaLogic || (entry.Kind == "prefix" && entry.Patch.PatchMethod.ReturnType == typeof(bool)))
			.Select(static entry => entry.Target)
			.Concat(CopiedCounterRelics.SelectMany(GetHookMethods))
			.SelectMany(withAsyncBody)
			.Distinct()
			.Select(method => $"{Describe(method)} {computeHash(method)}")
			.Order(StringComparer.Ordinal);
	}

	private static IEnumerable<MethodBase> GetHookMethods(Type model)
	{
		return model.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
			.Where(static method => !method.IsSpecialName && !method.Name.StartsWith('<'));
	}

	private static IEnumerable<(string Id, bool CopiesVanillaLogic, string Kind, Patch Patch, MethodBase Target)> GetPackPatches()
	{
		foreach (MethodBase target in Harmony.GetAllPatchedMethods())
		{
			Patches patches = Harmony.GetPatchInfo(target);
			(string Kind, IEnumerable<Patch> Items)[] groups =
			[
				("prefix", patches.Prefixes),
				("postfix", patches.Postfixes),
				("transpiler", patches.Transpilers),
				("finalizer", patches.Finalizers)
			];
			foreach ((string kind, IEnumerable<Patch> items) in groups)
			{
				foreach (Patch patch in items)
				{
					if (patch.PatchMethod.DeclaringType is { } declaring
						&& declaring.Assembly == typeof(ModEntry).Assembly
						&& FindMetadata(declaring) is { } metadata)
					{
						yield return (metadata.Id, metadata.CopiesVanillaLogic, kind, patch, target);
					}
				}
			}
		}
	}

	private static PackPatchAttribute? FindMetadata(Type type)
	{
		return type.GetCustomAttribute<PackPatchAttribute>()
			?? (type.DeclaringType is { } outer ? FindMetadata(outer) : null);
	}

	private static string Describe(MethodBase method)
	{
		return $"{method.DeclaringType?.FullName}.{method.Name}({string.Join(", ", method.GetParameters().Select(static parameter => parameter.ParameterType.Name))})";
	}

	/// <summary>纯函数回归：阶段档位合并与升级吊杀全伤害倍率（不依赖战斗进程）。</summary>
	private static IEnumerable<string> CheckPureHelpers()
	{
		(string Label, int Actual, int Expected)[] tierChecks =
		[
			("act1", EnemyHexStageTier.ResolveTier(1, 0), 1),
			("act2", EnemyHexStageTier.ResolveTier(2, 1), 2),
			("act3", EnemyHexStageTier.ResolveTier(3, 2), 3),
			("extra stage after act1", EnemyHexStageTier.ResolveTier(1, 3), 3),
			("stale act index with act model index 2", EnemyHexStageTier.ResolveTier(1, 2), 3),
			("endless floor keeps tier 3", EnemyHexStageTier.ResolveTier(3, 0), 3),
			("unknown stage keeps baseline", EnemyHexStageTier.ResolveTier(2, -1), 2)
		];
		foreach ((string label, int actual, int expected) in tierChecks)
		{
			if (actual != expected)
			{
				yield return $"stage tier {label}: expected {expected}, got {actual}";
			}
		}

		(string Label, decimal Actual, decimal Expected)[] hangChecks =
		[
			("no vanilla stacks", HangAllDamageCompat.ResolveMultiplier(2m, 0, false), 2m),
			("vanilla 2 on non-Hang damage", HangAllDamageCompat.ResolveMultiplier(2m, 2, false), 4m),
			("vanilla 8 on non-Hang damage", HangAllDamageCompat.ResolveMultiplier(2m, 8, false), 16m),
			("Hang card is not double counted", HangAllDamageCompat.ResolveMultiplier(2m, 8, true), 2m),
			("power not applying stays 1", HangAllDamageCompat.ResolveMultiplier(1m, 8, false), 1m),
			("vanilla 1 is not a multiplier", HangAllDamageCompat.ResolveMultiplier(4m, 1, false), 4m)
		];
		foreach ((string label, decimal actual, decimal expected) in hangChecks)
		{
			if (actual != expected)
			{
				yield return $"hang all-damage {label}: expected {expected}, got {actual}";
			}
		}
	}

	private static IEnumerable<string> Compare(string file, IEnumerable<string> lines, string meaning, bool update)
	{
		string path = Path.Combine(FindSnapshotDirectory(), file);
		string[] actual = lines.ToArray();
		if (update)
		{
			File.WriteAllText(path, string.Join('\n', actual) + "\n");
			yield break;
		}

		string[] expected = File.Exists(path) ? File.ReadAllLines(path) : [];
		string[] differences =
		[
			.. expected.Except(actual).Select(static line => "  - " + line),
			.. actual.Except(expected).Select(static line => "  + " + line)
		];
		if (differences.Length > 0)
		{
			yield return $"{file}：{meaning}。\n{string.Join('\n', differences)}";
		}
	}

	private static string FindSnapshotDirectory([CallerFilePath] string sourceFile = "")
	{
		return Path.Combine(Path.GetDirectoryName(sourceFile)!, "snapshots");
	}
}
