using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Runs.History;
using MegaCrit.Sts2.Core.Unlocks;
using HextechRunes;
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
		problems.AddRange(CheckUniformDraw());
		problems.AddRange(CheckFireCurseRules());
		problems.AddRange(CheckViperKissAndSharedLifeRules());
		problems.AddRange(CheckWargodRules());
		problems.AddRange(CheckRound227Rules());
		problems.AddRange(CheckRound229Rules());
		problems.AddRange(CheckRound230Rules());
		problems.AddRange(CheckRound231Rules());
		problems.AddRange(CheckRound232Rules());
		problems.AddRange(CheckRound233EffectsRules());
		problems.AddRange(CheckRound234FireFlightRules());
		problems.AddRange(CheckRound235Rules());
		problems.AddRange(CheckRound236Rules());
		problems.AddRange(CheckRound237Rules());
		problems.AddRange(CheckRound238Rules());
		problems.AddRange(CheckRound242Rules());
		problems.AddRange(CheckRound244Rules());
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

	/// <summary>纯函数回归：阶段档位合并（不依赖战斗进程）。</summary>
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
	}

	/// <summary>火堆诅咒规则纯函数回归：图标隐藏、图例高亮白名单、首次选择清字迹。</summary>
	private static IEnumerable<string> CheckFireCurseRules()
	{
		foreach (MapPointType type in Enum.GetValues<MapPointType>())
		{
			bool hideWithCampfire = FireCurseRules.ShouldHideNormalMapPointByPlayerCurse(type, campfireCurseEnabled: true);
			bool expectedHide = type != MapPointType.RestSite;
			if (hideWithCampfire != expectedHide)
			{
				yield return $"fire curse player icon {type}: expected hide={expectedHide}, got {hideWithCampfire}";
			}
			if (!FireCurseRules.ShouldHideNormalMapPointByPlayerCurse(type, campfireCurseEnabled: false))
			{
				yield return $"fire curse player icon {type}: old rule should hide every point type";
			}
		}

		(MapPointType Type, bool Campfire, int Row, int CurrentRow, int Limit, bool Expected)[] enemyCases =
		[
			(MapPointType.RestSite, false, 10, 0, 3, true),
			(MapPointType.Monster, false, 10, 0, 3, true),
			(MapPointType.Monster, false, 3, 0, 3, false),
			(MapPointType.Elite, false, 4, 0, 3, true),
			(MapPointType.RestSite, true, 99, 0, 3, false),
			(MapPointType.Monster, true, 1, 0, 3, true),
			(MapPointType.Monster, true, 99, 0, 3, true),
			(MapPointType.Shop, true, 0, 0, 1, true)
		];
		foreach ((MapPointType type, bool campfire, int row, int currentRow, int limit, bool expected) in enemyCases)
		{
			bool actual = FireCurseRules.ShouldHideNormalMapPointByEnemyCurse(type, campfire, row, currentRow, limit);
			if (actual != expected)
			{
				yield return $"fire curse enemy icon {type} campfire={campfire} row={row}/{currentRow} limit={limit}: expected hide={expected}, got {actual}";
			}
		}

		foreach (MapPointType type in Enum.GetValues<MapPointType>())
		{
			if (!FireCurseRules.IsLegendHighlightAllowed(type, campfireCurseActive: false))
			{
				yield return $"fire curse legend {type}: should be allowed while no campfire curse is active";
			}
			bool expectedAllowed = type is MapPointType.RestSite or MapPointType.Unassigned;
			bool actualAllowed = FireCurseRules.IsLegendHighlightAllowed(type, campfireCurseActive: true);
			if (actualAllowed != expectedAllowed)
			{
				yield return $"fire curse legend {type}: expected allowed={expectedAllowed}, got {actualAllowed}";
			}
		}

		(bool Enabled, bool WasActive, bool IsActive, bool Expected)[] drawingCases =
		[
			(false, false, true, false),
			(true, false, true, true),
			(true, true, true, false),
			(true, false, false, false)
		];
		foreach ((bool enabled, bool wasActive, bool isActive, bool expected) in drawingCases)
		{
			bool actual = FireCurseRules.ShouldClearDrawingsForEnemySelection(enabled, wasActive, isActive);
			if (actual != expected)
			{
				yield return $"fire curse drawings enabled={enabled} wasActive={wasActive} isActive={isActive}: expected {expected}, got {actual}";
			}
		}
	}

	/// <summary>毒蛇之吻与玩家同生共死规则回归：3 点中毒、只触发一次、25% 复活血量、玩家方回合与持有者兜底。</summary>
	private static IEnumerable<string> CheckViperKissAndSharedLifeRules()
	{
		(bool AlreadyTriggered, int UnblockedDamage, bool HasSource, bool Expected)[] triggerCases =
		[
			(false, 1, true, true),
			(false, 7, true, true),
			(true, 7, true, false),
			(false, 0, true, false),
			(false, -3, true, false),
			(false, 7, false, false),
			(true, 7, false, false)
		];
		foreach ((bool alreadyTriggered, int unblockedDamage, bool hasSource, bool expected) in triggerCases)
		{
			bool actual = ViperKissRules.ShouldTrigger(alreadyTriggered, unblockedDamage, hasSource);
			if (actual != expected)
			{
				yield return $"viper kiss trigger already={alreadyTriggered} damage={unblockedDamage} source={hasSource}: expected {expected}, got {actual}";
			}
		}
		if (ViperKissRules.PoisonAmount != 3m)
		{
			yield return $"viper kiss poison amount: expected 3, got {ViperKissRules.PoisonAmount}";
		}

		(int MaxHp, decimal ExpectedHp)[] reviveCases =
		[
			(0, 1m), (1, 1m), (2, 1m), (3, 1m), (4, 1m), (5, 2m),
			(10, 3m), (40, 10m), (80, 20m), (100, 25m), (101, 26m), (1000, 250m)
		];
		foreach ((int maxHp, decimal expectedHp) in reviveCases)
		{
			decimal actual = SharedLifeReviveRules.ReviveHp(maxHp);
			if (actual != expectedHp)
			{
				yield return $"shared life revive hp maxHp={maxHp}: expected {expectedHp}, got {actual}";
			}
		}
		if (SharedLifeReviveRules.ReviveHpFraction != 0.25m)
		{
			yield return $"shared life hp fraction: expected 0.25, got {SharedLifeReviveRules.ReviveHpFraction}";
		}
		(int BaseSlots, int Current, int ExpectedMissing)[] orbCases =
		[
			(3, 0, 3), (3, 1, 2), (3, 3, 0), (3, 5, 0), (0, 0, 0), (0, 2, 0), (12, 0, 10), (3, -1, 3)
		];
		foreach ((int baseSlots, int current, int expectedMissing) in orbCases)
		{
			int actual = SharedLifeReviveRules.MissingBaseOrbCapacity(baseSlots, current);
			if (actual != expectedMissing)
			{
				yield return $"shared life orb capacity base={baseSlots} current={current}: expected {expectedMissing}, got {actual}";
			}
		}
		if (SharedLifeReviveRules.ShouldReviveAtSideEnd(CombatSide.Player) || !SharedLifeReviveRules.ShouldReviveAtSideEnd(CombatSide.Enemy))
		{
			yield return "shared life revive timing: must trigger at enemy side end (before next player turn)";
		}

		(bool HasHolder, bool AnyAlive, bool AnyDead, bool Expected)[] attemptCases =
		[
			(true, true, true, true),
			(false, true, true, false),
			(true, false, true, false),
			(true, true, false, false),
			(true, false, false, false)
		];
		foreach ((bool hasHolder, bool anyAlive, bool anyDead, bool expected) in attemptCases)
		{
			bool actual = SharedLifeReviveRules.ShouldAttemptRevive(hasHolder, anyAlive, anyDead);
			if (actual != expected)
			{
				yield return $"shared life attempt holder={hasHolder} alive={anyAlive} dead={anyDead}: expected {expected}, got {actual}";
			}
		}

		// 时机回归：玩家 187 必须走二参 AfterTurnEnd 虚方法（sealed 三参 AfterSideTurnEnd 会转调），
		// 不能再挂在 AfterPlayerTurnStart 或 BeforeSideTurnStart（否则复活者会漏掉回合开始 Hook）。
		MethodInfo[] rune187Methods = typeof(RzdiyHex187Rune)
			.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
		bool hasAfterTurnEnd = rune187Methods.Any(static method => method.Name == "AfterTurnEnd" && method.GetParameters().Length == 2);
		bool hasAfterPlayerTurnStart = rune187Methods.Any(static method => method.Name == "AfterPlayerTurnStart");
		bool hasBeforeSideTurnStart = rune187Methods.Any(static method => method.Name == "BeforeSideTurnStart");
		if (!hasAfterTurnEnd)
		{
			yield return "shared life timing: RzdiyHex187Rune must override 2-arg AfterTurnEnd";
		}
		if (hasAfterPlayerTurnStart || hasBeforeSideTurnStart)
		{
			yield return "shared life timing: RzdiyHex187Rune must not keep AfterPlayerTurnStart/BeforeSideTurnStart";
		}
	}
	/// <summary>五重战神规则回归：残暴/研习按层数结算（Counter），层数至少 1；跨角色候选池入口已绑定。</summary>
	private static IEnumerable<string> CheckWargodRules()
	{
		(int Amount, int Expected)[] stackCases = [(0, 1), (1, 1), (2, 2), (6, 6), (-2, 1)];
		foreach ((int amount, int expected) in stackCases)
		{
			int actual = RzdiyWargodRules.Stacks(amount);
			if (actual != expected)
			{
				yield return $"wargod stacks amount={amount}: expected {expected}, got {actual}";
			}
		}

		PowerModel[] powers = [new RzdiyBrutalityPower(), new RzdiyStudyPower()];
		foreach (PowerModel power in powers)
		{
			if (power.StackType != PowerStackType.Counter)
			{
				yield return $"wargod power {power.GetType().Name}: expected Counter, got {power.StackType}";
			}
		}

		if (HextechInternals.BuildSelectableRunePool == null)
		{
			yield return "cross-character candidates: HextechRunes BuildSelectableRunePool entry is unavailable";
		}

		if (!CrossCharacterHexes.UpgradeRuneRequirementBindingAvailable)
		{
			yield return "cross-character availability: CardUpgradeRuneBase deck-condition binding is unavailable";
		}
		if (!CrossCharacterHexes.IsCardUpgradeRune(typeof(BashUpgradeRune)))
		{
			yield return "cross-character availability: upstream BashUpgradeRune should be recognized as a CardUpgradeRuneBase";
		}
		if (CrossCharacterHexes.IsCardUpgradeRune(typeof(RzdiyHex188Rune)))
		{
			yield return "cross-character availability: RzdiyHex188Rune must not be treated as an upstream CardUpgradeRuneBase";
		}
		RelicModel bashUpgrade = new BashUpgradeRune();
		if (CrossCharacterHexes.UpgradeRuneMeetsDeckRequirement(bashUpgrade, []))
		{
			yield return "cross-character availability: BashUpgradeRune should not be offered with an empty deck";
		}
		if (!CrossCharacterHexes.UpgradeRuneMeetsDeckRequirement(bashUpgrade, [new Bash()]))
		{
			yield return "cross-character availability: BashUpgradeRune should be offered when Bash is in the deck";
		}
	}

	/// <summary>round229 回归：紧急降落（016）仅第三幕出现；登记仍为银 / 储君；炸弹人在固定站位场景（千足虫）同排可点击摆放。</summary>
	private static IEnumerable<string> CheckRound229Rules()
	{
		foreach (int actIndex in new[] { 0, 1, 3 })
		{
			if (RzdiyHex016Rune.IsOfferedInAct(actIndex))
			{
				yield return $"round229: 016 must not be offered in act index {actIndex}";
			}
		}

		if (!RzdiyHex016Rune.IsOfferedInAct(2))
		{
			yield return "round229: 016 should be offered only in act 3 (index 2)";
		}

		PlayerRuneRegistration? found = HextechInternals.GetPlayerRuneRegistrations()
			.Where(registration => registration.Type == typeof(RzdiyHex016Rune))
			.Cast<PlayerRuneRegistration?>()
			.FirstOrDefault();
		if (found is not { } registration)
		{
			yield return "round229: RzdiyHex016Rune is not registered";
		}
		else if (registration.Rarity != HextechRarityTier.Silver || registration.CharacterPool != PlayerRuneCharacterPool.Regent)
		{
			yield return $"round229: 016 expected Silver/Regent, got {registration.Rarity}/{registration.CharacterPool?.ToString() ?? "universal"}";
		}

		// 千足虫精英：3 段占满 3 个固定槽位（镜头缩放 0.87 后大致在 x=960/1262/1563、y=694），旧逻辑右侧越界后掉到 y≈946 的手牌区。
		(float X, float Y) millipede = BombLayoutRules.ChooseBesideFormation(
			1920f,
			164f,
			new BombLayoutRules.EnemyFootprint(960f, 694f, 357f),
			new BombLayoutRules.EnemyFootprint(1563.4f, 694f, 357f));
		if (Math.Abs(millipede.Y - 694f) > 0.01f || millipede.X < 90f || millipede.X >= 960f || millipede.X + 82f > 1920f - 8f + 0.01f)
		{
			yield return $"round229: millipede bomb placement should be on-screen and left of the formation on the same row, got ({millipede.X}, {millipede.Y})";
		}

		(float X, float Y) roomy = BombLayoutRules.ChooseBesideFormation(
			1920f,
			164f,
			new BombLayoutRules.EnemyFootprint(500f, 694f, 200f),
			new BombLayoutRules.EnemyFootprint(1200f, 694f, 200f));
		if (Math.Abs(roomy.X - 1400f) > 0.01f || Math.Abs(roomy.Y - 694f) > 0.01f)
		{
			yield return $"round229: bomb placement with room on the right expected (1400, 694), got ({roomy.X}, {roomy.Y})";
		}

		// 两侧都放不下：仍留在阵型同一行并夹进屏幕，不允许掉到下一行（旧逻辑会到 y≈946）。
		(float X, float Y) tight = BombLayoutRules.ChooseBesideFormation(
			1920f,
			164f,
			new BombLayoutRules.EnemyFootprint(300f, 694f, 700f),
			new BombLayoutRules.EnemyFootprint(1550f, 694f, 700f));
		if (Math.Abs(tight.Y - 694f) > 0.01f || tight.X < 90f || tight.X > 1830f)
		{
			yield return $"round229: tight-formation bomb placement should stay on the enemy row inside the screen, got ({tight.X}, {tight.Y})";
		}
	}

	/// <summary>round230 回归：咬人队友银 / 通用登记；最大生命归零时的玩家复活上限兜底与敌方复活占场移除规则。</summary>
	private static IEnumerable<string> CheckRound230Rules()
	{
		PlayerRuneRegistration? found = HextechInternals.GetPlayerRuneRegistrations()
			.Where(registration => registration.Type == typeof(RzdiyHex151Rune))
			.Cast<PlayerRuneRegistration?>()
			.FirstOrDefault();
		if (found is not { } registration)
		{
			yield return "round230: RzdiyHex151Rune is not registered";
		}
		else if (registration.Rarity != HextechRarityTier.Silver || registration.CharacterPool != null)
		{
			yield return $"round230: 151 expected Silver/universal, got {registration.Rarity}/{registration.CharacterPool?.ToString() ?? "universal"}";
		}

		(int MaxHp, int Expected)[] revivableMaxCases = [(0, 1), (1, 1), (7, 7)];
		foreach ((int maxHp, int expected) in revivableMaxCases)
		{
			int actual = SharedLifeReviveRules.RevivableMaxHp(maxHp);
			if (actual != expected)
			{
				yield return $"round230: RevivableMaxHp({maxHp}) expected {expected}, got {actual}";
			}
		}

		(int MaxHp, decimal Expected, string Label)[] reviveHpCases = [(0, 1m, "zero"), (1, 1m, "one"), (4, 1m, "four"), (8, 2m, "eight")];
		foreach ((int maxHp, decimal expected, string label) in reviveHpCases)
		{
			decimal actual = SharedLifeReviveRules.ReviveHp(maxHp);
			if (actual != expected)
			{
				yield return $"round230: ReviveHp({label}) expected {expected}, got {actual}";
			}
		}

		(int MaxHp, bool OtherAlive, bool Expected)[] lifeLinkCases = [(0, true, false), (0, false, false), (1, true, true), (1, false, false)];
		foreach ((int maxHp, bool otherAlive, bool expected) in lifeLinkCases)
		{
			bool actual = SharedLifeReviveRules.CanBeginLifeLinkRevive(maxHp, otherAlive);
			if (actual != expected)
			{
				yield return $"round230: CanBeginLifeLinkRevive({maxHp}, {otherAlive}) expected {expected}, got {actual}";
			}
		}

		(bool IsPlayer, bool IsDead, int MaxHp, decimal HealAmount, bool Expected)[] playerRestoreCases =
		[
			(true, true, 0, 1m, true),
			(true, true, 1, 1m, false),
			(true, false, 0, 1m, false),
			(true, true, 0, 0m, false),
			(false, true, 0, 1m, false)
		];
		foreach ((bool isPlayer, bool isDead, int maxHp, decimal healAmount, bool expected) in playerRestoreCases)
		{
			bool actual = ZeroMaxHpCompatRules.NeedsPlayerMaxHpRestore(isPlayer, isDead, maxHp, healAmount);
			if (actual != expected)
			{
				yield return $"round230: NeedsPlayerMaxHpRestore({isPlayer}, {isDead}, {maxHp}, {healAmount}) expected {expected}, got {actual}";
			}
		}

		(bool IsEnemy, int MaxHp, bool KnownKeeper, bool OtherKeeper, bool Expected)[] enemyRemovalCases =
		[
			(true, 0, true, false, true),
			(true, 0, true, true, false),
			(true, 0, false, false, false),
			(true, 1, true, false, false),
			(false, 0, true, false, false)
		];
		foreach ((bool isEnemy, int maxHp, bool knownKeeper, bool otherKeeper, bool expected) in enemyRemovalCases)
		{
			bool actual = ZeroMaxHpCompatRules.ShouldForceEnemyRemoval(isEnemy, maxHp, knownKeeper, otherKeeper);
			if (actual != expected)
			{
				yield return $"round230: ShouldForceEnemyRemoval({isEnemy}, {maxHp}, {knownKeeper}, {otherKeeper}) expected {expected}, got {actual}";
			}
		}
	}

	/// <summary>round231 回归：敌方蛇吞象实际/文案 4%；升级：新生之喜先古池覆盖共享与全部角色池（排除转化牌与不可战斗生成牌）。</summary>
	private static IEnumerable<string> CheckRound231Rules()
	{
		EnsureTestModelDb();
		decimal poisonMaxHpPercent = RzdiyHex165EnemyPower.PoisonMaxHpPercent;
		if (poisonMaxHpPercent != 4m)
		{
			yield return $"round231: 165 PoisonMaxHpPercent expected 4, got {poisonMaxHpPercent}";
		}

		(int MaxHp, int Expected)[] poisonCases = [(0, 1), (1, 1), (24, 1), (25, 1), (49, 1), (50, 2), (99, 3), (100, 4), (101, 4), (250, 10)];
		foreach ((int maxHp, int expected) in poisonCases)
		{
			int actual = RzdiyHex165EnemyPower.PoisonStacksFor(maxHp);
			if (actual != expected)
			{
				yield return $"round231: 165 PoisonStacksFor({maxHp}) expected {expected}, got {actual}";
			}
		}

		string[] languages = ["ara", "eng", "esp", "fra", "jpn", "kor", "ptb", "rus", "spa", "tha", "zhs"];
		foreach (string language in languages)
		{
			string path = Path.Combine(FindPackageDirectory(), "assets", "localization", language, "relics.json");
			using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
			string description = document.RootElement.GetProperty("RZDIY_HEX165_ENEMY_RUNE.description").GetString() ?? "";
			string enemyDescription = document.RootElement.GetProperty("rzdiyHex165EnemyRune.enemyDescription").GetString() ?? "";
			if (!description.Contains("[blue]4%[/blue]", StringComparison.Ordinal)
				|| !enemyDescription.Contains("[blue]4%[/blue]", StringComparison.Ordinal)
				|| enemyDescription.Contains("[blue]5%[/blue]", StringComparison.Ordinal))
			{
				yield return $"round231: 165 localization {language} expected 4% in description/enemyDescription";
			}
		}

		List<CardPoolModel> pools = RzdiyHex029Rules.AncientSourcePools().ToList();
		if (!pools.Contains(ModelDb.CardPool<EventCardPool>()))
		{
			yield return "round231: 029 ancient source pools missing EventCardPool";
		}
		foreach (CharacterModel character in ModelDb.AllCharacters)
		{
			if (!pools.Contains(character.CardPool))
			{
				yield return $"round231: 029 ancient source pools missing {character.Id.Entry}";
			}
		}

		List<CardModel> ancients = pools
			.SelectMany(static pool => pool.AllCards)
			.Where(static card => card.Rarity == CardRarity.Ancient)
			.DistinctBy(static card => card.Id)
			.OrderBy(static card => card.Id.Entry, StringComparer.Ordinal)
			.ToList();
		string[] expectedAncients =
		[
			"APOTHEOSIS", "APPARITION", "BIASED_COGNITION", "BRIGHTEST_FLAME", "CORRUPTION", "FORBIDDEN_GRIMOIRE", "LOST_LUTE",
			"MAUL", "RELAX", "THE_SEALED_THRONE", "WHISTLE", "WISH", "WRAITH_FORM"
		];
		string[] actualAncients = ancients
			.Where(RzdiyHex029Rules.IsEligibleAncient)
			.Select(static card => card.Id.Entry)
			.OrderBy(static entry => entry, StringComparer.Ordinal)
			.ToArray();
		if (!actualAncients.SequenceEqual(expectedAncients))
		{
			yield return $"round231: 029 eligible ancients expected [{string.Join(", ", expectedAncients)}], got [{string.Join(", ", actualAncients)}]";
		}
		if (ArchaicTooth.TranscendenceCards.Any(card => actualAncients.Contains(card.Id.Entry, StringComparer.Ordinal)))
		{
			yield return "round231: 029 eligible ancients must exclude ArchaicTooth transcendence cards";
		}
		if (actualAncients.Contains("ABUNDANCE", StringComparer.Ordinal) || actualAncients.Contains("NEOWS_FURY", StringComparer.Ordinal))
		{
			yield return "round231: 029 eligible ancients must exclude CanBeGeneratedInCombat=false cards";
		}

		int eventAncients = ModelDb.CardPool<EventCardPool>().AllCards.Count(RzdiyHex029Rules.IsEligibleAncient);
		int regentAncients = ModelDb.CardPool<RegentCardPool>().AllCards.Count(RzdiyHex029Rules.IsEligibleAncient);
		if (eventAncients != 7 || regentAncients != 1)
		{
			yield return $"round231: 029 ancient source counts expected Event=7/Regent=1, got Event={eventAncients}/Regent={regentAncients}";
		}

		List<CardModel> colorless = CardFactory.FilterForCombat(ModelDb.CardPool<ColorlessCardPool>().AllCards).ToList();
		List<CardModel> combined = RzdiyHex029Rules.CombineCandidates(colorless, ancients.Where(RzdiyHex029Rules.IsEligibleAncient), static _ => true);
		if (combined.Count != colorless.Count + expectedAncients.Length
			|| combined.Count(static card => card.Rarity == CardRarity.Ancient) != expectedAncients.Length
			|| combined.Select(static card => card.Id).Distinct().Count() != combined.Count)
		{
			yield return $"round231: 029 combined pool expected {colorless.Count}+{expectedAncients.Length}, got {combined.Count} (ancients {combined.Count(static card => card.Rarity == CardRarity.Ancient)})";
		}
		if (!combined.Any(static card => card.Id.Entry == "THE_SEALED_THRONE"))
		{
			yield return "round231: 029 combined pool missing TheSealedThrone";
		}
	}

	/// <summary>round232 回归：树叶药膏只选可变化的基础打击/防御（营养汤 Eternal 兼容）；无目标/重复标签与遗物池可发放判定。</summary>
	private static IEnumerable<string> CheckRound232Rules()
	{
		EnsureTestModelDb();
		LeafyPoulticeCardState Strike(bool transformable = true, bool basic = true) => new(basic, true, false, transformable);
		LeafyPoulticeCardState Defend(bool transformable = true, bool basic = true) => new(basic, false, true, transformable);
		LeafyPoulticeCardState Both(bool transformable = true, bool basic = true) => new(basic, true, true, transformable);

		(string Label, LeafyPoulticeCardState[] Cards, bool Safe, int? Strike, int? Defend)[] cases =
		[
			("normal strike+defend", [Strike(), Defend()], false, 0, 1),
			("nutritious soup makes strike eternal", [Strike(false), Defend()], true, null, 1),
			("soup and no defend", [Strike(false)], true, null, null),
			("no strike, defend available", [Defend()], false, null, 0),
			("no defend, strike available", [Strike()], false, 0, null),
			("both tags eternal", [Both(false)], true, null, null),
			("empty deck", Array.Empty<LeafyPoulticeCardState>(), true, null, null),
			("non-basic strike+defend", [Strike(basic: false), Defend(basic: false)], true, null, null),
			("basic card without tags", [new LeafyPoulticeCardState(true, false, false, true)], true, null, null),
			("first strike eternal, second valid", [Strike(false), Strike(), Defend()], true, 1, 2),
			("first defend eternal, second valid", [Strike(), Defend(false), Defend()], true, 0, 2),
			("defend eternal", [Strike(), Defend(false)], true, 0, null),
			("same card both tags", [Both()], true, 0, null),
			("later eternal strike ignored by vanilla", [Strike(), Strike(false), Defend()], false, 0, 2),
			("only defend eternal", [Defend(false)], true, null, null),
		];
		foreach ((string label, LeafyPoulticeCardState[] cards, bool safe, int? strike, int? defend) in cases)
		{
			bool actualSafe = LeafyPoulticeCompatRules.NeedsSafePath(cards);
			LeafyPoulticeTargets targets = LeafyPoulticeCompatRules.ChooseTargets(cards);
			if (actualSafe != safe || targets.StrikeIndex != strike || targets.DefendIndex != defend || targets.HasAny != (strike.HasValue || defend.HasValue) || LeafyPoulticeCompatRules.HasAnyTransformableTarget(cards) != (strike.HasValue || defend.HasValue))
			{
				yield return $"round232: leafy rule [{label}] expected safe={safe} strike={strike} defend={defend}, got safe={actualSafe} strike={targets.StrikeIndex} defend={targets.DefendIndex}";
			}
		}

		RelicModel leafy = ModelDb.Relic<LeafyPoultice>();
		RelicModel soup = ModelDb.Relic<NutritiousSoup>();
		if (!AncientRelicSetup.IsAvailableForGrant(leafy, true) || AncientRelicSetup.IsAvailableForGrant(leafy, false))
		{
			yield return "round232: leafy availability should follow transformable-target result";
		}
		if (!AncientRelicSetup.IsAvailableForGrant(soup, false))
		{
			yield return "round232: non-leafy ancient availability should not depend on leafy targets";
		}

		CardModel strikeCard = ModelDb.Card<StrikeIronclad>();
		CardModel defendCard = ModelDb.Card<DefendIronclad>();
		if (strikeCard.Rarity != CardRarity.Basic || !strikeCard.Tags.Contains(CardTag.Strike))
		{
			yield return "round232: StrikeIronclad expected Basic Strike tag";
		}
		if (defendCard.Rarity != CardRarity.Basic || !defendCard.Tags.Contains(CardTag.Defend))
		{
			yield return "round232: DefendIronclad expected Basic Defend tag";
		}
	}

	/// <summary>round233 回归：080 免疫虚弱+脆弱（不再免疫易伤）；062 每幕首领前篝火层；180 “首次使充能球满”判定与 11 语文案。</summary>
	private static IEnumerable<string> CheckRound233EffectsRules()
	{
		EnsureTestModelDb();

		// 080：用真实 PowerModel 实例验证只拦虚弱/脆弱，不再拦易伤；减层、他人、力量等不拦。
		PowerModel weak = ModelDb.Power<WeakPower>();
		PowerModel frail = ModelDb.Power<FrailPower>();
		PowerModel vulnerable = ModelDb.Power<VulnerablePower>();
		PowerModel strength = ModelDb.Power<StrengthPower>();
		(string Label, PowerModel Power, bool TargetIsOwner, decimal Amount, bool Expected)[] powerCases =
		[
			("weak +1 owner", weak, true, 1m, true),
			("frail +1 owner", frail, true, 1m, true),
			("vulnerable +1 owner", vulnerable, true, 1m, false),
			("weak -1 owner", weak, true, -1m, false),
			("frail 0 owner", frail, true, 0m, false),
			("weak +1 other creature", weak, false, 1m, false),
			("frail +1 other creature", frail, false, 1m, false),
			("strength +2 owner", strength, true, 2m, false),
			("strength -2 owner", strength, true, -2m, false),
		];
		foreach ((string label, PowerModel power, bool targetIsOwner, decimal amount, bool expected) in powerCases)
		{
			if (RzdiyHex080Rune.ShouldBlockPower(power, targetIsOwner, amount) != expected)
			{
				yield return $"round233: 080 block [{label}] expected {expected} for {power.GetType().Name}";
			}
		}
		if (frail.Type != PowerType.Debuff || frail.StackType != PowerStackType.Counter)
		{
			yield return $"round233: FrailPower expected debuff/counter, got {frail.Type}/{frail.StackType}";
		}
		if (typeof(RzdiyHex080Rune).GetMethod(nameof(RzdiyHex080Rune.TryModifyPowerAmountReceived), BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly) == null)
		{
			yield return "round233: RzdiyHex080Rune must override TryModifyPowerAmountReceived";
		}
		// 人工制品与 080 共用 TryModifyPowerAmountReceived；监听顺序为生物能力→玩家遗物，人工制品先结算。
		if (typeof(ArtifactPower).GetMethod(nameof(ArtifactPower.TryModifyPowerAmountReceived), BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly) == null)
		{
			yield return "round233: ArtifactPower should still participate in TryModifyPowerAmountReceived";
		}

		// 062：每次新幕地图都经 ModifyGeneratedMap→MapAugmentation.Apply 在首领前追加一层篝火。
		// 这里用本体 MockCraftedActMap 搭一张可离线验证的图，检查追加层结构、连线与重复 Apply 的幂等。
		int restLayers = MapAugmentation.ExtraRestSiteLayers;
		string restKey = MapAugmentation.RestSiteKey;
		if (restLayers != 1 || restKey != "rest-site")
		{
			yield return $"round233: 062 rest layer constants expected 1/rest-site, got {restLayers}/{restKey}";
		}
		MethodInfo? modifyMap = typeof(RzdiyHex062Rune).GetMethod(nameof(RzdiyHex062Rune.ModifyGeneratedMap), BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
		if (modifyMap == null
			|| modifyMap.ReturnType != typeof(ActMap)
			|| !modifyMap.GetParameters().Select(static parameter => parameter.ParameterType).SequenceEqual([typeof(IRunState), typeof(ActMap), typeof(int)]))
		{
			yield return "round233: 062 must override ModifyGeneratedMap(IRunState, ActMap, int) returning ActMap";
		}
		if (typeof(RzdiyHex062Rune).GetMethod(nameof(RzdiyHex062Rune.AfterObtained), BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly) == null)
		{
			yield return "round233: 062 must override AfterObtained to refresh the current act at act start";
		}
		MapPoint start = new(0, -1);
		MapPoint boss = new(1, 3);
		MockCraftedActMap seeded = new(2, 3, start, boss);
		seeded.Put(0, 2, MapPointType.Monster);
		seeded.Put(1, 2, MapPointType.Monster);
		seeded.GetPoint(0, 2)!.AddChildPoint(boss);
		seeded.GetPoint(1, 2)!.AddChildPoint(boss);
		AugmentedActMap augmented = new(seeded);
		int rowsBefore = augmented.GetRowCount();
		int bossRowBefore = augmented.BossMapPoint.coord.row;
		augmented.AppendLayersBeforeBoss(MapPointType.RestSite, restLayers, restKey);
		if (augmented.GetRowCount() != rowsBefore + 1 || augmented.BossMapPoint.coord.row != bossRowBefore + 1)
		{
			yield return $"round233: 062 rest layer expected rows {rowsBefore}->{rowsBefore + 1} and boss row {bossRowBefore}->{bossRowBefore + 1}, got {augmented.GetRowCount()}/{augmented.BossMapPoint.coord.row}";
		}
		List<MapPoint> addedRow = augmented.GetPointsInRow(augmented.GetRowCount() - 1).OrderBy(static point => point.coord.col).ToList();
		List<MapPoint> priorLastRow = augmented.GetPointsInRow(augmented.GetRowCount() - 2).ToList();
		if (addedRow.Count != 2 || addedRow.Any(static point => point.PointType != MapPointType.RestSite))
		{
			yield return $"round233: 062 added row expected 2 RestSite nodes, got {addedRow.Count} [{string.Join(", ", addedRow.Select(static point => point.PointType))}]";
		}
		if (addedRow.Any(point => !point.Children.Contains(augmented.BossMapPoint))
			|| priorLastRow.Any(point => point.Children.Contains(augmented.BossMapPoint))
			|| priorLastRow.Count != 2
			|| priorLastRow.Any(point => !point.Children.Any(addedRow.Contains)))
		{
			yield return "round233: 062 added RestSite row must sit between the previous last row and the boss";
		}
		augmented.AppendLayersBeforeBoss(MapPointType.RestSite, restLayers, restKey);
		if (augmented.GetRowCount() != rowsBefore + 1 || augmented.BossMapPoint.coord.row != bossRowBefore + 1)
		{
			yield return "round233: 062 rest layer must be applied once per map even when multiple owners trigger Apply";
		}
		if (!ReferenceEquals(MapAugmentation.Apply(null!, seeded), seeded))
		{
			yield return "round233: MapAugmentation.Apply must leave non-Standard/Spoils maps untouched";
		}
		// 静态断言接线：每幕新地图走 ModifyGeneratedMap→Apply；062 拥有者映射到 1 层 RestSite；幕初获得刷新当前幕。
		string mapAugmentationSource = File.ReadAllText(Path.Combine(FindPackageDirectory(), "src", "Map", "MapAugmentation.cs"));
		string rune062Source = File.ReadAllText(Path.Combine(FindPackageDirectory(), "src", "Runes", "RzdiyHex062Rune.cs"));
		if (!mapAugmentationSource.Contains("IsOwned<RzdiyHex062Rune>(runState)", StringComparison.Ordinal)
			|| !mapAugmentationSource.Contains("result.AppendLayersBeforeBoss(MapPointType.RestSite, ExtraRestSiteLayers, RestSiteKey)", StringComparison.Ordinal))
		{
			yield return "round233: MapAugmentation must map 062 ownership to the RestSite layer";
		}
		if (!rune062Source.Contains("MapAugmentation.Apply(runState, map)", StringComparison.Ordinal)
			|| !rune062Source.Contains("MapAugmentation.RefreshCurrentActAsync", StringComparison.Ordinal))
		{
			yield return "round233: 062 must route ModifyGeneratedMap to Apply and refresh the current act on pickup";
		}

		// 180：原版只有 OrbCmd.Channel 会加球并在成功入队后派发 AfterOrbChanneled；激发/触发只减球或结算，加栏位只会更不满。
		(int Capacity, int OrbCount, bool Expected)[] orbCases =
		[
			(0, 0, false), (0, 3, false), (-1, 0, false),
			(3, 0, false), (3, 2, false), (3, 3, true), (3, 4, true),
		];
		foreach ((int capacity, int orbCount, bool expected) in orbCases)
		{
			if (RzdiyHex180Rune.IsOrbQueueFull(capacity, orbCount) != expected)
			{
				yield return $"round233: 180 full-queue capacity={capacity} orbs={orbCount} expected {expected}";
			}
		}
		MethodInfo? afterOrbChanneled = typeof(RzdiyHex180Rune).GetMethod(nameof(RzdiyHex180Rune.AfterOrbChanneled), BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
		if (afterOrbChanneled == null || afterOrbChanneled.ReturnType != typeof(Task))
		{
			yield return "round233: 180 must trigger from AfterOrbChanneled";
		}
		if (typeof(RzdiyHex180Rune).GetMethod(nameof(RzdiyHex180Rune.AfterOrbEvoked), BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly) != null)
		{
			yield return "round233: 180 should not trigger from AfterOrbEvoked (evoking only frees orb slots)";
		}
		if (typeof(RzdiyHex180Rune).GetField("_triggeredThisTurn", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly) == null)
		{
			yield return "round233: 180 must keep a per-turn trigger flag";
		}
		string rune180Source = File.ReadAllText(Path.Combine(FindPackageDirectory(), "src", "Runes", "RzdiyHex173_188Runes.cs"));
		if (!rune180Source.Contains("EnsureTurnScopedStateCurrent(() => _triggeredThisTurn = false)", StringComparison.Ordinal)
			|| !rune180Source.Contains("!IsOrbQueueFull(queue.Capacity, queue.Orbs.Count) || !TryConsumeTurnProc(ref _triggeredThisTurn)", StringComparison.Ordinal)
			|| !rune180Source.Contains("CreateCard<RzdiyRecursionCard>(Owner)", StringComparison.Ordinal)
			|| !rune180Source.Contains("card.AddKeyword(CardKeyword.Exhaust)", StringComparison.Ordinal)
			|| !rune180Source.Contains("CardCmd.Upgrade(card, CardPreviewStyle.None)", StringComparison.Ordinal))
		{
			yield return "round233: 180 must reset per turn, consume once on full queue, and add an upgraded Exhaust Recursion+";
		}

		// 11 语 062/080/180 文案：逐字对齐期望值，并检查关键字/BBCode 语义。
		(string Key, IReadOnlyDictionary<string, string> Expected)[] localizationCases =
		[
			("RZDIY_HEX062_RUNE.description", Round233Expectations.Relic062),
			("RZDIY_HEX080_RUNE.description", Round233Expectations.Relic080),
			("RZDIY_HEX180_RUNE.description", Round233Expectations.Relic180),
		];
		foreach (string language in Round233Expectations.Languages)
		{
			string path = Path.Combine(FindPackageDirectory(), "assets", "localization", language, "relics.json");
			using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
			foreach ((string key, IReadOnlyDictionary<string, string> expected) in localizationCases)
			{
				string actual = document.RootElement.GetProperty(key).GetString() ?? "";
				if (!string.Equals(actual, expected[language], StringComparison.Ordinal))
				{
					yield return $"round233: {language} {key} expected \"{expected[language]}\", got \"{actual}\"";
				}
			}
			string desc062 = document.RootElement.GetProperty("RZDIY_HEX062_RUNE.description").GetString() ?? "";
			string desc080 = document.RootElement.GetProperty("RZDIY_HEX080_RUNE.description").GetString() ?? "";
			string desc180 = document.RootElement.GetProperty("RZDIY_HEX180_RUNE.description").GetString() ?? "";
			if (language == "zhs")
			{
				if (!desc062.Contains("每层额外增加", StringComparison.Ordinal) || !desc062.Contains("[gold]篝火[/gold]", StringComparison.Ordinal))
				{
					yield return "round233: zhs 062 must say 每层 and keep 篝火 keyword";
				}
				if (!desc080.Contains("[gold]虚弱[/gold]", StringComparison.Ordinal) || !desc080.Contains("[gold]脆弱[/gold]", StringComparison.Ordinal) || desc080.Contains("易伤", StringComparison.Ordinal))
				{
					yield return "round233: zhs 080 must say 虚弱+脆弱 and not 易伤";
				}
				if (!desc180.Contains("首次使[gold]充能球[/gold]满", StringComparison.Ordinal))
				{
					yield return "round233: zhs 180 must say 首次使充能球满";
				}
			}
			else
			{
				if (!desc062.Contains("each", StringComparison.OrdinalIgnoreCase) && !desc062.Contains("cada", StringComparison.OrdinalIgnoreCase) && !desc062.Contains("chaque", StringComparison.OrdinalIgnoreCase) && !desc062.Contains("каждого", StringComparison.OrdinalIgnoreCase) && !desc062.Contains("كل", StringComparison.Ordinal) && !desc062.Contains("각", StringComparison.Ordinal) && !desc062.Contains("各層", StringComparison.Ordinal) && !desc062.Contains("แต่ละ", StringComparison.Ordinal))
				{
					yield return $"round233: {language} 062 must say each act";
				}
				if (!desc180.Contains("fill your [gold]Orb slots[/gold]", StringComparison.Ordinal))
				{
					yield return $"round233: {language} 180 must use fill your Orb slots";
				}
			}
		}
	}
	/// <summary>round234 火堆飞行回归：072/073/074 同一次候选判定、无预览强制可点、旅行启用重算、历史行槽同步与补丁挂载。</summary>
	private static IEnumerable<string> CheckRound234FireFlightRules()
	{
		EnsureTestModelDb();
		static bool HasPostfix(MethodBase? method, string nestedTypeSuffix)
		{
			if (method == null)
			{
				return false;
			}
			Patches? info = Harmony.GetPatchInfo(method);
			return info != null && info.Postfixes.Any(patch => patch.PatchMethod.DeclaringType?.FullName?.EndsWith(nestedTypeSuffix, StringComparison.Ordinal) == true);
		}

		static bool HasPrefix(MethodBase? method, string nestedTypeSuffix)
		{
			if (method == null)
			{
				return false;
			}
			Patches? info = Harmony.GetPatchInfo(method);
			return info != null && info.Prefixes.Any(patch => patch.PatchMethod.DeclaringType?.FullName?.EndsWith(nestedTypeSuffix, StringComparison.Ordinal) == true);
		}

		MethodInfo? previewGetter = AccessTools.PropertyGetter(typeof(NMapPoint), "IsTravelable");
		Patches? previewInfo = previewGetter == null ? null : Harmony.GetPatchInfo(previewGetter);
		if (previewInfo != null && previewInfo.Postfixes.Any(patch => patch.PatchMethod.DeclaringType?.Assembly == typeof(ModEntry).Assembly))
		{
			yield return "round234: preview IsTravelable postfix must be removed";
		}
		if (typeof(RzdiyHex072Rune).GetNestedType("RestSitePreviewPatch", BindingFlags.NonPublic) != null
			|| typeof(RzdiyHex072Rune).GetNestedType("SidewaysTravelPatch", BindingFlags.NonPublic) != null
			|| typeof(RzdiyHex072Rune).GetNestedType("SidewaysHistoryPatch", BindingFlags.NonPublic) != null
			|| typeof(RzdiyHex074Rune).GetNestedType("RestSiteBacktrackPatch", BindingFlags.NonPublic) != null)
		{
			yield return "round234: old per-rune travel/history/preview patches should be removed";
		}

		if (!HasPostfix(AccessTools.Method(typeof(MapTravel), nameof(MapTravel.GetTravelablePointsFrom)), "FireFlightTravel+ExtraTravelPatch"))
		{
			yield return "round234: map.fire-flight.extra-travel postfix not installed";
		}
		if (!HasPostfix(AccessTools.Method(typeof(NMapScreen), nameof(NMapScreen.SetTravelEnabled)), "FireFlightTravel+EnableRecalculatePatch"))
		{
			yield return "round234: map.fire-flight.enable-recalculate postfix not installed";
		}
		if (!HasPostfix(AccessTools.Method(typeof(RunState), nameof(RunState.AppendToMapPointHistory)), "FireFlightHistory+AppendHistoryPatch"))
		{
			yield return "round234: map.fire-flight.history-append postfix not installed";
		}
		if (!HasPostfix(AccessTools.PropertyGetter(typeof(RunState), nameof(RunState.CurrentMapPointHistoryEntry)), "FireFlightHistory+CurrentHistoryPatch"))
		{
			yield return "round234: map.fire-flight.history-current postfix not installed";
		}
		if (!HasPostfix(AccessTools.Method(typeof(RunState), nameof(RunState.FromSerializable)), "FireFlightHistory+LoadHistoryPatch"))
		{
			yield return "round234: map.fire-flight.history-load postfix not installed";
		}
		if (!HasPostfix(AccessTools.Method(typeof(NMapScreen), "RecalculateTravelability"), "LastRowTravelPatch"))
		{
			yield return "round234: map.last-row-travel postfix not installed";
		}
		if (!HasPrefix(AccessTools.Method(typeof(RunState), nameof(RunState.AddVisitedMapCoord)), "RevisitPatch"))
		{
			yield return "round234: map.revisit prefix not installed";
		}
		if (!HasPostfix(AccessTools.Method(typeof(WingedBoots), nameof(WingedBoots.ShouldAllowFreeTravel)), "RzdiyHex073Rune+WingedBootsMultiplayerPatch"))
		{
			yield return "round234: 073 WingedBoots multiplayer postfix not installed";
		}
		if (typeof(VanillaMembers).GetField("MapScreenRecalculateTravelability", BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null) == null)
		{
			yield return "round234: NMapScreen.RecalculateTravelability reflection missing";
		}

		MapPoint start = new(0, 0) { PointType = MapPointType.Ancient };
		MapPoint boss = new(1, 7) { PointType = MapPointType.Boss };
		MockCraftedActMap map = new(7, 8, start, boss);
		map.Put(0, 4, MapPointType.Monster);
		map.Put(2, 4, MapPointType.Monster);
		map.Put(0, 5, MapPointType.RestSite);
		map.Put(2, 5, MapPointType.Monster);
		map.Put(4, 5, MapPointType.RestSite);
		map.Put(1, 6, MapPointType.Monster);
		map.Put(3, 6, MapPointType.Monster);
		map.GetPoint(0, 5)!.AddChildPoint(map.GetPoint(1, 6)!);
		MapPoint rest = map.GetPoint(0, 5)!;
		LocalContext.NetId = null;
		RunState MakeRun(params string[] relicNames)
		{
			RunState run = RunState.CreateForTest();
			run.Map = map;
			run.AddVisitedMapCoord(new MapCoord(0, 4));
			run.AddVisitedMapCoord(new MapCoord(0, 5));
			var player = run.Players[0];
			foreach (string name in relicNames)
			{
				RelicModel relic = name switch
				{
					"072" => ModelDb.Relic<RzdiyHex072Rune>().ToMutable(),
					"073" => ModelDb.Relic<RzdiyHex073Rune>().ToMutable(),
					"074" => ModelDb.Relic<RzdiyHex074Rune>().ToMutable(),
					_ => throw new ArgumentOutOfRangeException(nameof(relicNames), name, "unexpected test relic")
				};
				player.AddRelicInternal(relic, -1, silent: true);
			}
			LocalContext.NetId = player.NetId;
			return run;
		}

		(string Label, string[] Relics, string Expected)[] travelCases =
		[
			("control", [], "(1, 6)"),
			("072 same row", ["072"], "(1, 6),(2, 5),(4, 5)"),
			("073 free next row", ["073"], "(1, 6),(3, 6)"),
			("074 previous row", ["074"], "(1, 6),(2, 4)"),
			("072+074", ["072", "074"], "(1, 6),(2, 5),(4, 5),(2, 4)"),
			("072+073+074", ["072", "073", "074"], "(1, 6),(3, 6),(2, 5),(4, 5),(2, 4)"),
		];
		foreach ((string label, string[] relics, string expected) in travelCases)
		{
			RunState run = MakeRun(relics);
			string actual = string.Join(',', MapTravel.GetTravelablePointsFrom(run, rest).Select(static point => $"({point.coord.col}, {point.coord.row})"));
			if (actual != expected)
			{
				yield return $"round234: fire-flight candidates [{label}] expected {expected}, got {actual}";
			}
			// UI 主路径：RecalculateTravelability 后缀直接调用 CollectTravelableForRest，不能再只依赖 MapTravel 后缀。
			string uiActual = string.Join(',', FireFlightTravel.CollectTravelableForRest(run, rest).Select(static point => $"({point.coord.col}, {point.coord.row})"));
			if (uiActual != expected)
			{
				yield return $"round234: UI fire-flight candidates [{label}] expected {expected}, got {uiActual}";
			}
		}
		// 实机问题回归：MapTravel.GetTravelablePointsFrom 会被 JIT 内联进已补丁的 RecalculateTravelability 包装器，
		// 因此 UI 后缀必须自己调用 CollectTravelableForRest（而不是依赖挂在 MapTravel 上的后缀）。
		MethodInfo? recalcPostfix = typeof(LastRowTravelPatch).GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic);
		byte[]? recalcIl = recalcPostfix?.GetMethodBody()?.GetILAsByteArray();
		int helperToken = typeof(FireFlightTravel).GetMethod("CollectTravelableForRest", BindingFlags.Static | BindingFlags.NonPublic)!.MetadataToken;
		bool callsCollectHelper = recalcIl != null && Enumerable.Range(0, Math.Max(0, recalcIl.Length - 4)).Any(index =>
			(recalcIl[index] is 0x28 or 0x6F) && BitConverter.ToInt32(recalcIl, index + 1) == helperToken);
		if (!callsCollectHelper)
		{
			yield return "round235: RecalculateTravelability postfix must call FireFlightTravel.CollectTravelableForRest (MapTravel postfix can be inlined away)";
		}
		LocalContext.NetId = null;

		// 联机语义：每名玩家只按自己（本地）持有的火堆飞行海克斯计算候选；远程持有者不改变本地可选项。
		RelicModel MakeRelic(string name) => name switch
		{
			"072" => ModelDb.Relic<RzdiyHex072Rune>().ToMutable(),
			"073" => ModelDb.Relic<RzdiyHex073Rune>().ToMutable(),
			"074" => ModelDb.Relic<RzdiyHex074Rune>().ToMutable(),
			_ => throw new ArgumentOutOfRangeException(nameof(name), name, "unexpected test relic")
		};
		string MultiplayerCandidates(bool localHolder, string? relicName)
		{
			Player local = Player.CreateForNewRun<Deprived>(UnlockState.all, 1uL);
			Player remote = Player.CreateForNewRun<Deprived>(UnlockState.all, 2uL);
			RunState run = RunState.CreateForTest(players: [local, remote]);
			run.Map = map;
			run.AddVisitedMapCoord(new MapCoord(0, 4));
			run.AddVisitedMapCoord(new MapCoord(0, 5));
			if (relicName != null)
			{
				(localHolder ? local : remote).AddRelicInternal(MakeRelic(relicName), -1, silent: true);
			}
			LocalContext.NetId = local.NetId;
			try
			{
				return string.Join(',', MapTravel.GetTravelablePointsFrom(run, rest).Select(static point => $"({point.coord.col}, {point.coord.row})"));
			}
			finally
			{
				LocalContext.NetId = null;
			}
		}
		(string Label, bool LocalHolder, string RelicName, string Expected)[] multiplayerCases =
		[
			("remote 072 only", false, "072", "(1, 6)"),
			("local 072", true, "072", "(1, 6),(2, 5),(4, 5)"),
			("remote 073 only", false, "073", "(1, 6)"),
			("local 073", true, "073", "(1, 6),(3, 6)"),
			("remote 074 only", false, "074", "(1, 6)"),
			("local 074", true, "074", "(1, 6),(2, 4)"),
		];
		foreach ((string label, bool localHolder, string relicName, string expected) in multiplayerCases)
		{
			string actual = MultiplayerCandidates(localHolder, relicName);
			if (actual != expected)
			{
				yield return $"round234: multiplayer candidates [{label}] expected {expected}, got {actual}";
			}
		}

		static MapPointHistoryEntry Entry(MapPointType type) => new() { MapPointType = type };
		List<MapPointHistoryEntry> forward = [Entry(MapPointType.Ancient), Entry(MapPointType.Monster), Entry(MapPointType.Elite), Entry(MapPointType.Shop), Entry(MapPointType.RestSite), Entry(MapPointType.Monster)];
		MapPointHistoryEntry forward6 = Entry(MapPointType.Boss);
		forward.Add(forward6);
		if (FireFlightHistory.ReindexAfterAppend(forward, 6) || forward.Count != 7 || forward[6] != forward6)
		{
			yield return "round234: normal forward history append should stay unchanged";
		}

		List<MapPointHistoryEntry> sameRow = [Entry(MapPointType.Ancient), Entry(MapPointType.Monster), Entry(MapPointType.Elite), Entry(MapPointType.Shop), Entry(MapPointType.Monster), Entry(MapPointType.RestSite)];
		MapPointHistoryEntry sameRow5 = Entry(MapPointType.Monster);
		sameRow.Add(sameRow5);
		if (!FireFlightHistory.ReindexAfterAppend(sameRow, 5) || sameRow.Count != 6 || sameRow[5] != sameRow5 || !ReferenceEquals(FireFlightHistory.ResolveCurrentEntry(sameRow, 5), sameRow5))
		{
			yield return "round234: same-row history should replace row 5 and stay current";
		}

		List<MapPointHistoryEntry> back = [Entry(MapPointType.Ancient), Entry(MapPointType.Monster), Entry(MapPointType.Elite), Entry(MapPointType.Shop), Entry(MapPointType.Monster), Entry(MapPointType.RestSite)];
		MapPointHistoryEntry restOld = back[5];
		MapPointHistoryEntry back4 = Entry(MapPointType.Treasure);
		back.Add(back4);
		if (!FireFlightHistory.ReindexAfterAppend(back, 4) || back.Count != 6 || back[4] != back4 || back[5] != restOld || !ReferenceEquals(FireFlightHistory.ResolveCurrentEntry(back, 4), back4))
		{
			yield return "round234: backward history should replace row 4 while keeping row 5 and current cursor";
		}

		MapPointHistoryEntry forward5 = Entry(MapPointType.Monster);
		back.Add(forward5);
		if (!FireFlightHistory.ReindexAfterAppend(back, 5) || back.Count != 6 || back[5] != forward5 || back[4] != back4 || !ReferenceEquals(FireFlightHistory.ResolveCurrentEntry(back, 5), forward5))
		{
			yield return "round234: forward after backward should replace row 5 and stay current";
		}

		if (FireFlightHistory.ResolveCurrentEntry(back, 99) != null)
		{
			yield return "round234: current history resolver should ignore out-of-range row";
		}

		List<MapPointHistoryEntry> legacy = [Entry(MapPointType.Ancient), Entry(MapPointType.Monster), Entry(MapPointType.Elite), Entry(MapPointType.Shop), Entry(MapPointType.Monster), Entry(MapPointType.RestSite), Entry(MapPointType.Treasure), Entry(MapPointType.Monster)];
		MapCoord[] legacyVisited = [new(0, 0), new(0, 1), new(0, 2), new(0, 3), new(0, 4), new(0, 5), new(1, 4), new(1, 5)];
		List<MapPointHistoryEntry>? normalized = FireFlightHistory.NormalizeLegacyAppendOnly(legacy, legacyVisited);
		if (normalized == null || normalized.Count != 6 || normalized[4] != legacy[6] || normalized[5] != legacy[7] || normalized[0] != legacy[0])
		{
			yield return "round234: legacy 074 append-only history should normalize to row slots";
		}
		if (FireFlightHistory.NormalizeLegacyAppendOnly(legacy, [.. legacyVisited, new MapCoord(2, 5)]) != null)
		{
			yield return "round234: legacy normalization must skip old 072 row-indexed history (counts differ)";
		}
		if (FireFlightHistory.NormalizeLegacyAppendOnly(legacy.Take(6).ToList(), legacyVisited.Take(6).ToArray()) != null)
		{
			yield return "round234: normal row-indexed history should not be rewritten";
		}
	}

	/// <summary>round235：死亡证明 010 的 ChoiceHistory 重写与固定选择记录兼容回归。</summary>
	private static IEnumerable<string> CheckRound235Rules()
	{
		const string history = "[{\"actIndex\":0,\"playerSlot\":0,\"choiceOrdinal\":0,\"rarity\":\"Gold\",\"options\":[\"RZDIY_HEX058_RUNE\",\"LOOP_RUNE\",\"COLOR_DISCOVERY_RUNE\"],\"selected\":\"RZDIY_HEX058_RUNE\",\"rerollCount\":3},{\"actIndex\":1,\"playerSlot\":0,\"choiceOrdinal\":0,\"rarity\":\"Prismatic\",\"options\":[\"RZDIY_HEX010_RUNE\",\"LOOP_RUNE\",\"COLOR_DISCOVERY_RUNE\"],\"selected\":\"RZDIY_HEX010_RUNE\",\"rerollCount\":1}]";
		if (!DeathCertificateChoiceRules.TryRewriteSelectedChoice(history, 1, 0, "RZDIY_HEX010_RUNE", "RZDIY_HEX074_RUNE", out string updated))
		{
			yield return "round235: death certificate choice history rewrite should find act1 selected=010";
		}
		else
		{
			using System.Text.Json.JsonDocument doc = System.Text.Json.JsonDocument.Parse(updated);
			System.Text.Json.JsonElement[] records = [.. doc.RootElement.EnumerateArray()];
			System.Text.Json.JsonElement first = records[0];
			System.Text.Json.JsonElement second = records[1];
			if (first.GetProperty("selected").GetString() != "RZDIY_HEX058_RUNE")
			{
				yield return "round235: other choice records must stay untouched";
			}
			if (second.GetProperty("selected").GetString() != "RZDIY_HEX074_RUNE")
			{
				yield return "round235: rewritten choice record selected should be the actual granted hex";
			}
			string[] options = [.. second.GetProperty("options").EnumerateArray().Select(static item => item.GetString() ?? string.Empty)];
			if (!options.Contains("RZDIY_HEX074_RUNE") || !options.Contains("RZDIY_HEX010_RUNE") || second.GetProperty("rerollCount").GetInt32() != 1 || second.GetProperty("rarity").GetString() != "Prismatic")
			{
				yield return "round235: rewritten choice record should keep original fields and add the granted hex to options";
			}
		}

		if (DeathCertificateChoiceRules.TryRewriteSelectedChoice(history, 2, 0, "RZDIY_HEX010_RUNE", "RZDIY_HEX074_RUNE", out _))
		{
			yield return "round235: choice history rewrite must ignore missing acts";
		}
		if (DeathCertificateChoiceRules.TryRewriteSelectedChoice(history, 1, 1, "RZDIY_HEX010_RUNE", "RZDIY_HEX074_RUNE", out _))
		{
			yield return "round235: choice history rewrite must ignore other player slots";
		}
		if (DeathCertificateChoiceRules.TryRewriteSelectedChoice("not-json", 1, 0, "RZDIY_HEX010_RUNE", "RZDIY_HEX074_RUNE", out _)
			|| DeathCertificateChoiceRules.TryRewriteSelectedChoice(null, 1, 0, "RZDIY_HEX010_RUNE", "RZDIY_HEX074_RUNE", out _))
		{
			yield return "round235: malformed or empty choice history must be ignored";
		}
		if (!HextechInternals.DeathCertificateChoiceBindingAvailable)
		{
			yield return "round235: upstream ChoiceHistory/selection journal bindings for death certificate are unavailable";
		}
	}

	/// <summary>round236 回归：火堆诅咒新小字；营养汤锁打击时仍可变防御、无目标时隐藏的规则矩阵；涅奥事件过滤补丁存在。</summary>
	private static IEnumerable<string> CheckRound236Rules()
	{
		const string expectedToggleDescription = "使诅咒项链的“房间类型不可见”效果不可使用右侧的便捷框观察，并添加只显示火堆内容的效果";
		string actualToggleDescription = FireCurseConfigToggle.ToggleDescription;
		if (actualToggleDescription != expectedToggleDescription)
		{
			yield return $"round236: fire curse toggle description mismatch: {actualToggleDescription}";
		}
		string actualGen1Description = FireCurseConfigToggle.Gen1CardArtToggleDescription;
		if (actualGen1Description != "为一代的海克斯卡牌添加对应一代稀有度边框")
		{
			yield return "round236: gen1 card art toggle description should stay unchanged";
		}
		if (FireCurseConfigToggle.ToggleTitle != "是否启用火堆诅咒" || !FireCurseConfigToggle.ToggleDescription.Contains("右侧的便捷框观察", StringComparison.Ordinal) || FireCurseConfigToggle.ToggleDescription.Contains("右下角", StringComparison.Ordinal))
		{
			yield return "round236: fire curse toggle title/description should use the new wording only";
		}
		if (typeof(FireCurseConfigToggle).GetField("ToggleDescription", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public) is not { IsLiteral: true } field
			|| !string.Equals(field.GetRawConstantValue() as string, expectedToggleDescription, StringComparison.Ordinal))
		{
			yield return "round236: ToggleDescription must remain a compile-time literal used by the settings UI";
		}

		LeafyPoulticeCardState Strike(bool transformable = true) => new(true, true, false, transformable);
		LeafyPoulticeCardState Defend(bool transformable = true) => new(true, false, true, transformable);
		(string Label, LeafyPoulticeCardState[] Cards, bool Safe, int? Strike, int? Defend)[] cases =
		[
			// 用户现场：营养汤给 4 张基础打击加 Eternal，牌库仍有 3 张可变化基础防御。
			("soup 4 eternal strikes + 3 transformable defends", [Strike(false), Strike(false), Strike(false), Strike(false), Defend(), Defend(), Defend()], true, null, 4),
			// 营养汤 + 防御也被锁完：没有任何可变化目标，应隐藏且不发。
			("soup 4 eternal strikes + 3 eternal defends", [Strike(false), Strike(false), Strike(false), Strike(false), Defend(false), Defend(false), Defend(false)], true, null, null),
			// 前面的打击被锁，后面仍有可变化打击：只挑可变化的那张，不能因为第一张被锁就整体跳过。
			("eternal strikes then a transformable strike", [Strike(false), Strike(false), Strike(), Defend()], true, 2, 3),
			// 前面是可变化防御、后面是不可变化防御：仍应只挑可变化防御。
			("defend first, later defend eternal", [Defend(), Defend(false), Strike(false)], true, null, 0),
			// 只有一张可变化打击、其它全 Eternal：必须出现并只变这一张。
			("single transformable strike among eternal", [Strike(false), Defend(false), Strike()], true, 2, null),
			// 没有基础打击/防御：隐藏。
			("no basic strike or defend", [new LeafyPoulticeCardState(true, false, false, true)], true, null, null),
		];
		foreach ((string label, LeafyPoulticeCardState[] cards, bool safe, int? strike, int? defend) in cases)
		{
			bool actualSafe = LeafyPoulticeCompatRules.NeedsSafePath(cards);
			LeafyPoulticeTargets targets = LeafyPoulticeCompatRules.ChooseTargets(cards);
			if (actualSafe != safe || targets.StrikeIndex != strike || targets.DefendIndex != defend || targets.HasAny != (strike.HasValue || defend.HasValue) || LeafyPoulticeCompatRules.HasAnyTransformableTarget(cards) != (strike.HasValue || defend.HasValue))
			{
				yield return $"round236: leafy rule [{label}] expected safe={safe} strike={strike} defend={defend}, got safe={actualSafe} strike={targets.StrikeIndex} defend={targets.DefendIndex}";
			}
		}

		Type? neowFilter = typeof(LeafyPoulticeCompat).GetNestedType("NeowLeafyPoulticeFilterPatch", BindingFlags.NonPublic);
		if (neowFilter == null || neowFilter.GetCustomAttribute<PackPatchAttribute>()?.Id != "shared.leafy-poultice.neow-filter")
		{
			yield return "round236: Neow leafy poultice filter patch is missing or has an unexpected id";
		}
		if (typeof(MegaCrit.Sts2.Core.Models.Events.Neow).GetProperty("CurseOptions", BindingFlags.Instance | BindingFlags.NonPublic) == null)
		{
			yield return "round236: Neow.CurseOptions target for the leafy poultice filter was not found";
		}
	}

	/// <summary>round237 回归：五重战神一代残暴/研习图标与动画等待；控制台诅咒项链地图刷新；火堆版敌我描述 11 语。</summary>
	private static IEnumerable<string> CheckRound237Rules()
	{
		static bool IlCalls(MethodBase? method, MethodBase? target)
		{
			if (method == null || target == null)
			{
				return false;
			}
			byte[]? il = method.GetMethodBody()?.GetILAsByteArray();
			if (il == null)
			{
				return false;
			}
			for (int i = 0; i <= il.Length - 5; i++)
			{
				if (il[i] is not (0x28 or 0x6F))
				{
					continue;
				}
				int token = BitConverter.ToInt32(il, i + 1);
				try
				{
					// 跨程序集调用在 IL 里是 MemberRef（0x0A...），应先解析成 MethodInfo 再比较所属模块与 MethodDef。
					MethodBase? called = method.Module.ResolveMethod(token);
					if (called != null && called.Module == target.Module && called.MetadataToken == target.MetadataToken)
					{
						return true;
					}
				}
				catch (ArgumentException)
				{
					// 泛型上下文或无法解析的 token：继续扫描。
				}
			}
			return false;
		}

		(Type Power, string FileName, string Sha256, int Size)[] iconCases =
		[
			(typeof(RzdiyBrutalityPower), "rzdiyBrutalityPower.png", "c14b501b9748a2c9e1850486027a79727d61ebf7ca23b588a56c1a10fa6abcdd", 8507),
			(typeof(RzdiyStudyPower), "rzdiyStudyPower.png", "c092839f7bc0ebb287c238f9c2021018ff47b9a27bd0c73bf887f95f1d5550e2", 5223),
		];
		foreach ((Type power, string fileName, string sha, int size) in iconCases)
		{
			string expectedPath = PackAssets.PowerImages + fileName;
			if (PowerIconPatches.IconPathFor(power) != expectedPath)
			{
				yield return $"round237: {power.Name} icon path expected {expectedPath}, got {PowerIconPatches.IconPathFor(power) ?? "(null)"}";
			}
			string fullPath = Path.Combine(FindPackageDirectory(), "assets", "images", "powers", fileName);
			if (!File.Exists(fullPath))
			{
				yield return $"round237: missing icon asset {fileName}";
				continue;
			}
			byte[] bytes = File.ReadAllBytes(fullPath);
			string actualSha = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)).ToLowerInvariant();
			if (bytes.Length != size || actualSha != sha)
			{
				yield return $"round237: {fileName} expected size={size} sha={sha}, got size={bytes.Length} sha={actualSha}";
			}
			if (bytes.Length < 24 || bytes[0] != 0x89 || bytes[1] != 0x50 || bytes[2] != 0x4E || bytes[3] != 0x47)
			{
				yield return $"round237: {fileName} is not a PNG";
			}
			else
			{
				int width = (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19];
				int height = (bytes[20] << 24) | (bytes[21] << 16) | (bytes[22] << 8) | bytes[23];
				if (width != 128 || height != 128)
				{
					yield return $"round237: {fileName} expected 128x128, got {width}x{height}";
				}
			}
		}

		float settleFast = RzdiyWargodRules.AnimationSettleFastSeconds;
		float settleStandard = RzdiyWargodRules.AnimationSettleStandardSeconds;
		if (settleFast != 0.8f || settleStandard != 1.6f || settleStandard < settleFast || settleFast <= 0f)
		{
			yield return "round237: wargod animation settle wait constants expected 0.8f fast / 1.6f standard";
		}
		if (!RzdiyWargodRules.ShouldWaitForAnimation(true) || RzdiyWargodRules.ShouldWaitForAnimation(false))
		{
			yield return "round237: wargod should wait for animation only when at least one power applied";
		}
		MethodInfo? settle = typeof(MegaCrit.Sts2.Core.Commands.Cmd).GetMethods(BindingFlags.Static | BindingFlags.Public).FirstOrDefault(static m => m.Name == nameof(MegaCrit.Sts2.Core.Commands.Cmd.CustomScaledWait));
		MethodInfo? shouldWait = typeof(RzdiyWargodRules).GetMethod(nameof(RzdiyWargodRules.ShouldWaitForAnimation), BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
		Type? wargodStateMachine = typeof(RzdiyHex188Rune).GetNestedTypes(BindingFlags.NonPublic).FirstOrDefault(static type => type.Name.Contains("BeforeCombatStart", StringComparison.Ordinal));
		MethodInfo? wargodMoveNext = wargodStateMachine?.GetMethod("MoveNext", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
		if (!IlCalls(wargodMoveNext, settle))
		{
			yield return "round237: RzdiyHex188Rune.BeforeCombatStart must await Cmd.CustomScaledWait after applying its powers";
		}
		if (!IlCalls(wargodMoveNext, shouldWait))
		{
			yield return "round237: RzdiyHex188Rune.BeforeCombatStart must gate the animation wait on RzdiyWargodRules.ShouldWaitForAnimation";
		}

		MethodInfo refresh = typeof(FireCurseMap).GetMethod(nameof(FireCurseMap.RefreshLocalMapPointVisuals), BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)!;
		MethodInfo refreshAll = typeof(NMapScreen).GetMethod(nameof(NMapScreen.RefreshAllPointVisuals), BindingFlags.Instance | BindingFlags.Public)!;
		if (!IlCalls(refresh, refreshAll))
		{
			yield return "round237: FireCurseMap.RefreshLocalMapPointVisuals must call NMapScreen.RefreshAllPointVisuals";
		}
		if (!IlCalls(typeof(RzdiyHex117Rune).GetMethod(nameof(RzdiyHex117Rune.AfterObtained), BindingFlags.Instance | BindingFlags.Public), refresh))
		{
			yield return "round237: RzdiyHex117Rune.AfterObtained must refresh map point visuals (console-added 117)";
		}
		if (!IlCalls(typeof(RzdiyHex117Rune).GetMethod(nameof(RzdiyHex117Rune.AfterRemoved), BindingFlags.Instance | BindingFlags.Public), refresh))
		{
			yield return "round237: RzdiyHex117Rune.AfterRemoved must refresh map point visuals";
		}
		if (!IlCalls(typeof(FireCurseEnemySelectionPatch).GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic), refresh))
		{
			yield return "round237: enemy 169 selection patch must refresh map point visuals on active-state change";
		}
		if (!IlCalls(typeof(FireCurseMapOpenRefreshPatch).GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic), refresh))
		{
			yield return "round237: NMapScreen.Open postfix must refresh map point visuals";
		}
		PackPatchAttribute? openPatch = typeof(FireCurseMapOpenRefreshPatch).GetCustomAttribute<PackPatchAttribute>();
		if (openPatch?.Id != "shared.fire-curse.map-open-refresh" || !openPatch.Optional)
		{
			yield return "round237: map open refresh patch metadata expected shared.fire-curse.map-open-refresh (Optional)";
		}

		foreach (string language in Round237Expectations.Languages)
		{
			string path = Path.Combine(FindPackageDirectory(), "assets", "localization", language, "relics.json");
			using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
			string player = document.RootElement.GetProperty("RZDIY_HEX117_RUNE.description_fire_curse").GetString() ?? "";
			string enemy = document.RootElement.GetProperty("RZDIY_HEX169_ENEMY_RUNE.description_fire_curse").GetString() ?? "";
			string enemyPreview = document.RootElement.GetProperty("rzdiyHex169EnemyRune.enemyDescription_fire_curse").GetString() ?? "";
			if (player != Round237Expectations.Relic117FireCurse[language])
			{
				yield return $"round237: 117 fire-curse description {language} mismatch: {player}";
			}
			if (enemy != Round237Expectations.Enemy169FireCurse[language])
			{
				yield return $"round237: 169 fire-curse description {language} mismatch: {enemy}";
			}
			if (enemyPreview != Round237Expectations.Enemy169FireCurse[language])
			{
				yield return $"round237: 169 fire-curse enemyDescription {language} mismatch: {enemyPreview}";
			}
		}
	}
	/// <summary>round238 回归：纸伤难愈玩家侧结算、符文圆顶悬浮提示/意图状态机兼容、一代卡真实分层外观与第三开关。</summary>
	private static IEnumerable<string> CheckRound238Rules()
	{
		static bool IlCalls(MethodBase? method, MethodBase? target)
		{
			if (method == null || target == null)
			{
				return false;
			}
			byte[]? il = method.GetMethodBody()?.GetILAsByteArray();
			if (il == null)
			{
				return false;
			}
			for (int i = 0; i <= il.Length - 5; i++)
			{
				if (il[i] is not (0x28 or 0x6F))
				{
					continue;
				}
				int token = BitConverter.ToInt32(il, i + 1);
				try
				{
					MethodBase? called = method.Module.ResolveMethod(token);
					if (called != null && called.Module == target.Module && called.MetadataToken == target.MetadataToken)
					{
						return true;
					}
				}
				catch (ArgumentException)
				{
				}
			}
			return false;
		}

		static (int Width, int Height)? PngSize(string fullPath)
		{
			if (!File.Exists(fullPath))
			{
				return null;
			}
			byte[] bytes = File.ReadAllBytes(fullPath);
			if (bytes.Length < 24 || bytes[0] != 0x89 || bytes[1] != 0x50 || bytes[2] != 0x4E || bytes[3] != 0x47)
			{
				return (-1, -1);
			}
			int width = (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19];
			int height = (bytes[20] << 24) | (bytes[21] << 16) | (bytes[22] << 8) | bytes[23];
			return (width, height);
		}

		// 1) 纸伤难愈：玩家持有者对敌方造成未被格挡的攻击伤害才扣敌方最大生命；敌方持有/友伤/被格挡/非攻击都不走本补丁。
		(bool OwnerIsPlayer, bool DealerIsOwner, bool TargetIsEnemy, bool Powered, int Unblocked, bool Expected)[] paperCases =
		[
			(true, true, true, true, 3, true),
			(true, true, true, true, 0, false),
			(true, true, true, false, 3, false),
			(true, true, false, true, 3, false),
			(true, false, true, true, 3, false),
			(false, true, true, true, 3, false),
			(false, true, false, true, 3, false)
		];
		foreach ((bool ownerIsPlayer, bool dealerIsOwner, bool targetIsEnemy, bool powered, int unblocked, bool expected) in paperCases)
		{
			bool actual = PaperCutsPlayerCompatRules.ShouldReduceEnemyMaxHp(ownerIsPlayer, dealerIsOwner, targetIsEnemy, powered, unblocked);
			if (actual != expected)
			{
				yield return $"round238: paper cuts rule ({ownerIsPlayer},{dealerIsOwner},{targetIsEnemy},{powered},{unblocked}) expected {expected}, got {actual}";
			}
		}
		Type? paperPatch = typeof(PaperCutsPlayerCompat).GetNestedType("AfterDamageGivenPatch", BindingFlags.NonPublic);
		PackPatchAttribute? paperMeta = paperPatch?.GetCustomAttribute<PackPatchAttribute>();
		if (paperMeta?.Id != "shared.paper-cuts.player" || !paperMeta.Optional)
		{
			yield return "round238: paper cuts patch metadata expected shared.paper-cuts.player (Optional)";
		}
		MethodInfo? paperPostfix = paperPatch?.GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic);
		if (!IlCalls(paperPostfix, typeof(PaperCutsPlayerCompatRules).GetMethod(nameof(PaperCutsPlayerCompatRules.ShouldReduceEnemyMaxHp), BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)))
		{
			yield return "round238: PaperCuts Postfix must gate on PaperCutsPlayerCompatRules.ShouldReduceEnemyMaxHp";
		}
		Type? paperAsync = paperPatch?.GetNestedTypes(BindingFlags.NonPublic | BindingFlags.Public).FirstOrDefault(static type => type.Name.Contains("RunAfterAsync", StringComparison.Ordinal));
		MethodInfo? paperMoveNext = paperAsync?.GetMethod("MoveNext", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
		MethodInfo? loseMaxHp = typeof(CreatureCmd).GetMethod(nameof(CreatureCmd.LoseMaxHp), BindingFlags.Static | BindingFlags.Public, null, [typeof(PlayerChoiceContext), typeof(Creature), typeof(decimal), typeof(CardModel)], null);
		if (!IlCalls(paperMoveNext, loseMaxHp))
		{
			yield return "round238: player PaperCuts wrapper must call CreatureCmd.LoseMaxHp on the enemy target";
		}
		string paperSource = File.ReadAllText(Path.Combine(FindPackageDirectory(), "src", "Powers", "PaperCutsPlayerCompat.cs"));
		if (!paperSource.Contains("dealer", StringComparison.Ordinal) || !paperSource.Contains("target.IsEnemy", StringComparison.Ordinal) || !paperSource.Contains("IsPoweredAttack", StringComparison.Ordinal) || !paperSource.Contains("UnblockedDamage", StringComparison.Ordinal) || !paperSource.Contains("__result = RunAfterAsync", StringComparison.Ordinal))
		{
			yield return "round238: PaperCuts player compat source must keep dealer/target/powered/unblocked checks and wrap the original Task";
		}

		Type? tooltipPatch = typeof(PaperCutsPlayerTooltip).GetNestedType("SmartDescriptionPatch", BindingFlags.NonPublic);
		PackPatchAttribute? tooltipMeta = tooltipPatch?.GetCustomAttribute<PackPatchAttribute>();
		if (tooltipMeta?.Id != "shared.paper-cuts.player-tooltip" || !tooltipMeta.Optional)
		{
			yield return "round238: paper cuts player tooltip metadata expected shared.paper-cuts.player-tooltip (Optional)";
		}
		MethodInfo? tooltipPostfix = tooltipPatch?.GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic);
		if (tooltipPostfix == null)
		{
			yield return "round238: paper cuts player tooltip postfix missing";
		}
		string tooltipKey = PaperCutsPlayerTooltip.SmartDescriptionKey;
		if (tooltipKey != "RZDIY_PAPER_CUTS_POWER.smartDescription")
		{
			yield return "round238: player paper cuts tooltip key mismatch";
		}
		foreach (string language in Round237Expectations.Languages)
		{
			string powerPath = Path.Combine(FindPackageDirectory(), "assets", "localization", language, "powers.json");
			using JsonDocument powerDoc = JsonDocument.Parse(File.ReadAllText(powerPath));
			string tipText = powerDoc.RootElement.TryGetProperty(PaperCutsPlayerTooltip.SmartDescriptionKey, out JsonElement tip) ? tip.GetString() ?? "" : "";
			if (tipText.Length == 0 || !tipText.Contains("{Amount}", StringComparison.Ordinal) || tipText.Contains("{OwnerName}", StringComparison.Ordinal))
			{
				yield return $"round238: player paper cuts smartDescription missing/invalid in {language}";
			}
			if (language == "zhs" && tipText != "每当这个生物对敌人造成未被格挡的攻击伤害时，该敌人失去[blue]{Amount}[/blue]点[gold]最大生命[/gold]。")
			{
				yield return $"round238: player paper cuts zhs tooltip mismatch: {tipText}";
			}
		}

		// 2) 符文圆顶：鼠标悬停敌人时滤掉 Creature.HoverTips 中的意图条目（不再只是隐藏 NIntent 图标）。
		if (RzdiyHex118Rune.ShouldStripIntentHoverTips(true, true) is false || RzdiyHex118Rune.ShouldStripIntentHoverTips(false, true) || RzdiyHex118Rune.ShouldStripIntentHoverTips(true, false))
		{
			yield return "round238: runic dome hover rule expected hidden && monster only";
		}
		Type? hoverPatch = typeof(RzdiyHex118Rune).GetNestedType("IntentHoverTipsPatch", BindingFlags.NonPublic);
		PackPatchAttribute? hoverMeta = hoverPatch?.GetCustomAttribute<PackPatchAttribute>();
		if (hoverMeta?.Id != "rune.rzdiy-118.intent-tips" || !hoverMeta.Optional || !hoverMeta.Hexes.Contains(typeof(RzdiyHex118Rune)))
		{
			yield return "round238: runic dome hover patch metadata expected rune.rzdiy-118.intent-tips (Optional, hex 118)";
		}
		MethodInfo? hoverPostfix = hoverPatch?.GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic);
		if (!IlCalls(hoverPostfix, typeof(RzdiyHex118Rune).GetMethod(nameof(RzdiyHex118Rune.ShouldStripIntentHoverTips), BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)))
		{
			yield return "round238: creep hover postfix must use RzdiyHex118Rune.ShouldStripIntentHoverTips";
		}
		if (!IlCalls(hoverPostfix, typeof(AbstractIntent).GetMethod("GetHoverTip", BindingFlags.Instance | BindingFlags.Public)))
		{
			yield return "round238: hover postfix must compute intent hover-tip ids to remove them";
		}
		Type? intentIconPatch = typeof(RzdiyHex118Rune).GetNestedType("IntentIconPatch", BindingFlags.NonPublic);
		MethodInfo? intentIconPostfix = intentIconPatch?.GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic);
		MethodInfo? dismiss = typeof(IntentGraphRunicDomeCompat).GetMethod(nameof(IntentGraphRunicDomeCompat.DismissAllInstalled), BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
		if (!IlCalls(intentIconPostfix, dismiss) || !IlCalls(typeof(RzdiyHex118Rune).GetMethod(nameof(RzdiyHex118Rune.AfterObtained), BindingFlags.Instance | BindingFlags.Public), dismiss))
		{
			yield return "round238: runic dome intent icon refresh / AfterObtained must dismiss existing Intent Graph panels";
		}

		// 3) 意图状态机兼容：默认关闭；仅兼容开关开启 + 符文圆顶生效时抑制；动态接入 IntentGraphHost。
		foreach (bool compat in new[] { false, true })
		{
			foreach (bool dome in new[] { false, true })
			{
				bool expected = compat && dome;
				if (IntentGraphRunicDomeRules.ShouldSuppress(compat, dome) != expected)
				{
					yield return $"round238: intent graph compat rule ({compat},{dome}) expected {expected}";
				}
			}
		}
		PackPatchAttribute? intentGraphMeta = typeof(IntentGraphRunicDomeCompatPatch).GetCustomAttribute<PackPatchAttribute>();
		if (intentGraphMeta?.Id != "shared.intent-graph.runic-dome" || !intentGraphMeta.Optional || !intentGraphMeta.Hexes.Contains(typeof(RzdiyHex118Rune)))
		{
			yield return "round238: Intent Graph compat patch metadata expected shared.intent-graph.runic-dome (Optional, hex 118)";
		}
		MethodInfo? compatApply = typeof(IntentGraphRunicDomeCompatPatch).GetMethod("Apply", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
		MethodInfo? compatInstall = typeof(IntentGraphRunicDomeCompat).GetMethod(nameof(IntentGraphRunicDomeCompat.Install), BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
		if (!IlCalls(compatApply, compatInstall))
		{
			yield return "round238: Intent Graph compat PackPatch Apply must call IntentGraphRunicDomeCompat.Install";
		}
		string compatSource = File.ReadAllText(Path.Combine(FindPackageDirectory(), "src", "Compatibility", "IntentGraphRunicDomeCompat.cs"));
		foreach (string marker in new[] { "IntentGraph2.Utils.IntentGraphHost", "availableIntentGraphs", "AssemblyLoad", "CreatePrefix", "CreatePostfix", "DismissAllInstalled", "RunicDomeIntentGraphEnabled" })
		{
			if (!compatSource.Contains(marker, StringComparison.Ordinal))
			{
				yield return $"round238: Intent Graph compat source missing {marker}";
			}
		}
		if (!compatSource.Contains("hostType.GetMethod(\"Create\"", StringComparison.Ordinal) || !compatSource.Contains("hostType.GetMethod(\"Remove\"", StringComparison.Ordinal))
		{
			yield return "round238: Intent Graph compat must patch IntentGraphHost.Create and remove via IntentGraphHost.Remove";
		}

		// 4) 第三开关：默认关闭、逐字标题/小字、保存/重置/取消语义沿用同一注入点。
		string runicTitle = FireCurseConfigToggle.RunicDomeIntentGraphToggleTitle;
		string runicDescription = FireCurseConfigToggle.RunicDomeIntentGraphToggleDescription;
		if (runicTitle != "符文圆顶是否启用意图状态机兼容")
		{
			yield return $"round238: intent graph toggle title mismatch: {runicTitle}";
		}
		if (runicDescription != "启用后，符文圆顶的效果对于意图状态机的意图查看也会改为不可见")
		{
			yield return $"round238: intent graph toggle description mismatch: {runicDescription}";
		}
		if (FireCurseSettings.DefaultRunicDomeIntentGraphEnabled || typeof(FireCurseSettings).GetProperty("RunicDomeIntentGraphEnabled", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public) is null || typeof(FireCurseSettings).GetMethod("Save", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public, null, [typeof(bool), typeof(bool), typeof(bool)], null) is null)
		{
			yield return "round238: third setting must default off and have property + Save(bool,bool,bool)";
		}
		string settingsSource = File.ReadAllText(Path.Combine(FindPackageDirectory(), "src", "Shared", "FireCurseSettings.cs"));
		string toggleSource = File.ReadAllText(Path.Combine(FindPackageDirectory(), "src", "UI", "FireCurseSettingsPatches.cs"));
		if (!settingsSource.Contains("\"runic_dome_intent_graph_enabled\"", StringComparison.Ordinal) || !settingsSource.Contains("DefaultRunicDomeIntentGraphEnabled = false", StringComparison.Ordinal) || !toggleSource.Contains("RunicDomeIntentGraphValue", StringComparison.Ordinal) || !toggleSource.Contains("FireCurseSettings.Save(state.FireCurseValue, state.Gen1CardArtValue, state.RunicDomeIntentGraphValue)", StringComparison.Ordinal))
		{
			yield return "round238: config json key / default / UI state / three-arg save not wired";
		}

		// 5) 一代外观：19 张映射、角色色、类型、稀有度与 22 张真实素材全部对应。
		(Type Card, Gen1CardColor Color, Gen1CardRarity Rarity, CardType Kind, string Bg, string Frame)[] gen1Cases =
		[
			(typeof(RzdiyHex085Card), Gen1CardColor.Ironclad, Gen1CardRarity.Rare, CardType.Skill, "BgSkillRed.png", "FrameSkillRare.png"),
			(typeof(RzdiyAcupointCard), Gen1CardColor.Watcher, Gen1CardRarity.Common, CardType.Skill, "BgSkillPurple.png", "FrameSkillCommon.png"),
			(typeof(RzdiyGhostlyArmorCard), Gen1CardColor.Ironclad, Gen1CardRarity.Uncommon, CardType.Skill, "BgSkillRed.png", "FrameSkillUncommon.png"),
			(typeof(RzdiyRecursionCard), Gen1CardColor.Defect, Gen1CardRarity.Common, CardType.Skill, "BgSkillBlue.png", "FrameSkillCommon.png"),
			(typeof(RzdiyFissionCard), Gen1CardColor.Defect, Gen1CardRarity.Rare, CardType.Skill, "BgSkillBlue.png", "FrameSkillRare.png"),
			(typeof(RzdiyImmolateCard), Gen1CardColor.Ironclad, Gen1CardRarity.Rare, CardType.Attack, "BgAttackRed.png", "FrameAttackRare.png"),
			(typeof(RzdiyPhantomKillerCard), Gen1CardColor.Silent, Gen1CardRarity.Rare, CardType.Skill, "BgSkillGreen.png", "FrameSkillRare.png"),
			(typeof(RzdiySeekCard), Gen1CardColor.Defect, Gen1CardRarity.Rare, CardType.Skill, "BgSkillBlue.png", "FrameSkillRare.png"),
			(typeof(RzdiyInsightCard), Gen1CardColor.Colorless, Gen1CardRarity.Common, CardType.Skill, "BgSkillColorless.png", "FrameSkillCommon.png"),
			(typeof(RzdiyConsumeCard), Gen1CardColor.Defect, Gen1CardRarity.Uncommon, CardType.Skill, "BgSkillBlue.png", "FrameSkillUncommon.png"),
			(typeof(RzdiyHex129Card), Gen1CardColor.Defect, Gen1CardRarity.Uncommon, CardType.Power, "BgPowerBlue.png", "FramePowerUncommon.png"),
			(typeof(RzdiyHex135Card), Gen1CardColor.Watcher, Gen1CardRarity.Uncommon, CardType.Power, "BgPowerPurple.png", "FramePowerUncommon.png"),
			(typeof(RzdiyLessonLearnedCard), Gen1CardColor.Watcher, Gen1CardRarity.Rare, CardType.Attack, "BgAttackPurple.png", "FrameAttackRare.png"),
			(typeof(DeusExMachinaCard), Gen1CardColor.Watcher, Gen1CardRarity.Rare, CardType.Skill, "BgSkillPurple.png", "FrameSkillRare.png"),
			(typeof(MiracleCard), Gen1CardColor.Colorless, Gen1CardRarity.Common, CardType.Skill, "BgSkillColorless.png", "FrameSkillCommon.png"),
			(typeof(RzdiyNecronomicurseCard), Gen1CardColor.Curse, Gen1CardRarity.Common, CardType.Curse, "BgCurse.png", "FrameSkillCommon.png"),
			(typeof(DeathReaperCard), Gen1CardColor.Ironclad, Gen1CardRarity.Rare, CardType.Attack, "BgAttackRed.png", "FrameAttackRare.png"),
			(typeof(CatalystCard), Gen1CardColor.Silent, Gen1CardRarity.Uncommon, CardType.Skill, "BgSkillGreen.png", "FrameSkillUncommon.png"),
			(typeof(ReprogramCard), Gen1CardColor.Defect, Gen1CardRarity.Uncommon, CardType.Skill, "BgSkillBlue.png", "FrameSkillUncommon.png")
		];
		if (Gen1CardArtCatalog.Cards.Count != gen1Cases.Length)
		{
			yield return $"round238: gen1 catalog count expected {gen1Cases.Length}, got {Gen1CardArtCatalog.Cards.Count}";
		}
		string assetsRoot = Path.Combine(FindPackageDirectory(), "assets", "images", "gen1");
		HashSet<string> expectedFiles = new(StringComparer.Ordinal);
		foreach ((Type card, Gen1CardColor color, Gen1CardRarity rarity, CardType kind, string bgFile, string frameFile) in gen1Cases)
		{
			if (!Gen1CardArtCatalog.TryGetStyle(card, out Gen1CardStyle style))
			{
				yield return $"round238: gen1 catalog missing {card.Name}";
				continue;
			}
			if (style.Color != color || style.Rarity != rarity)
			{
				yield return $"round238: gen1 style {card.Name} expected {color}/{rarity}, got {style.Color}/{style.Rarity}";
			}
			string bgName = Gen1CardArtCatalog.BackgroundFileName(kind, style.Color);
			string frameName = Gen1CardArtCatalog.FrameFileName(kind, style.Rarity);
			string bannerName = Gen1CardArtCatalog.BannerFileName(style.Rarity);
			if (bgName != bgFile || frameName != frameFile)
			{
				yield return $"round238: gen1 asset names {card.Name} expected {bgFile}/{frameFile}, got {bgName}/{frameName}";
			}
			if (Gen1CardArtCatalog.BackgroundPath(kind, style.Color) != PackAssets.Gen1Images + "bg/" + bgFile || Gen1CardArtCatalog.FramePath(kind, style.Rarity) != PackAssets.Gen1Images + "frame/" + frameFile || Gen1CardArtCatalog.BannerPath(style.Rarity) != PackAssets.Gen1Images + "banner/" + bannerName)
			{
				yield return $"round238: gen1 resource paths mismatch for {card.Name}";
			}
			expectedFiles.Add("bg/" + bgFile);
			expectedFiles.Add("frame/" + frameFile);
			expectedFiles.Add("banner/" + bannerName);
		}
		if (Gen1CardArtCatalog.TryGetStyle(typeof(RzdiyHex188Rune), out _))
		{
			yield return "round238: non-card/table-external type must not receive gen1 style";
		}
		if (expectedFiles.Count != 18 || Directory.GetFiles(Path.Combine(assetsRoot, "bg"), "*.png").Length != 10 || Directory.GetFiles(Path.Combine(assetsRoot, "frame"), "*.png").Length != 5 || Directory.GetFiles(Path.Combine(assetsRoot, "banner"), "*.png").Length != 3)
		{
			yield return $"round238: gen1 asset set expected 18 (10 bg + 5 frame + 3 banner), got {expectedFiles.Count} referenced";
		}
		foreach (string relative in expectedFiles)
		{
			string fullPath = Path.Combine(assetsRoot, relative.Replace('/', Path.DirectorySeparatorChar));
			(int Width, int Height)? size = PngSize(fullPath);
			(int expectedWidth, int expectedHeight) = relative.StartsWith("banner/", StringComparison.Ordinal) ? (324, 76) : (300, 422);
			if (size == null || size.Value.Width != expectedWidth || size.Value.Height != expectedHeight)
			{
				yield return $"round238: gen1 asset {relative} expected {expectedWidth}x{expectedHeight}, got {size?.ToString() ?? "(missing)"}";
			}
		}
		float titleShift = Gen1CardArtOverlay.TitleLabelShiftY;
		if (titleShift != 12f)
		{
			yield return "round238: gen1 title label shift expected 12px to center on S1 ribbon";
		}
		PackPatchAttribute? overlayMeta = typeof(Gen1CardArtOverlay).GetNestedType("UpdatePortraitPatch", BindingFlags.NonPublic)?.GetCustomAttribute<PackPatchAttribute>();
		PackPatchAttribute? poolMeta = typeof(Gen1CardArtOverlay).GetNestedType("ReturnedFromPoolPatch", BindingFlags.NonPublic)?.GetCustomAttribute<PackPatchAttribute>();
		if (overlayMeta?.Id != "ui.gen1-card-art.overlay" || poolMeta?.Id != "ui.gen1-card-art.pool")
		{
			yield return "round238: gen1 overlay/pool PackPatch IDs must remain ui.gen1-card-art.overlay / ui.gen1-card-art.pool";
		}
		string overlaySource = File.ReadAllText(Path.Combine(FindPackageDirectory(), "src", "Visual", "Gen1CardArtOverlay.cs"));
		string catalogSource = File.ReadAllText(Path.Combine(FindPackageDirectory(), "src", "Visual", "Gen1CardArtCatalog.cs"));
		foreach (string marker in new[] { "RzdiyGen1Background", "RzdiyGen1Frame", "RzdiyGen1Banner", "BackgroundPath", "FramePath", "BannerPath", "SelfModulate", "RestoreOriginals", "OnReturnedFromPool", "TitleLabelShiftY" })
		{
			if (!overlaySource.Contains(marker, StringComparison.Ordinal))
			{
				yield return $"round238: gen1 overlay source missing {marker}";
			}
		}
		foreach (string forbidden in new[] { "StyleBoxFlat", "RimColorHex", "card_banner_", "RzdiyGen1ArtRim", "RzdiyGen1ArtFrame", "ArtFrameMaterialPath" })
		{
			if (overlaySource.Contains(forbidden, StringComparison.Ordinal) || catalogSource.Contains(forbidden, StringComparison.Ordinal))
			{
				yield return $"round238: old fake rim/material path still present: {forbidden}";
			}
		}
	}

	/// <summary>round242 回归：敌炸弹人严格按当前净缺口滚动累计（回血含已满未兑现一起回退、GainMaxHp+Heal 不重复扣减、整数 HP 阈值无 decimal 误差）；Hunter Killer 半血前不重复召唤。</summary>
	private static IEnumerable<string> CheckRound242Rules()
	{
		static bool IlCalls(MethodBase? method, MethodBase? target)
		{
			if (method == null || target == null)
			{
				return false;
			}
			byte[]? il = method.GetMethodBody()?.GetILAsByteArray();
			if (il == null)
			{
				return false;
			}
			for (int i = 0; i <= il.Length - 5; i++)
			{
				if (il[i] is not (0x28 or 0x6F))
				{
					continue;
				}
				int token = BitConverter.ToInt32(il, i + 1);
				try
				{
					MethodBase? called = method.Module.ResolveMethod(token);
					if (called != null && called.Module == target.Module && called.MetadataToken == target.MetadataToken)
					{
						return true;
					}
				}
				catch (ArgumentException)
				{
				}
			}
			return false;
		}

		// 1) 现场：121 血 / 第二幕 25%，炸弹每次清掉。旧版 90→84 会再召；新版 90→84 只累计 6 HP，不召；84→60 才满下一段。
		var hk = default(BombardierChargeState);
		int[] hpPath = [121, 90, 84, 60, 59, 30, 29];
		int[] expectedSummons = [1, 1, 2, 2, 3, 3];
		decimal[] expectedProgress = [0.75m, 6.75m, 0.5m, 1.5m, 0.25m, 1.25m];
		int summons = 0;
		for (int i = 1; i < hpPath.Length; i++)
		{
			int previous = hpPath[i - 1];
			int current = hpPath[i];
			decimal change = hk.Observe(121, current, current - previous);
			int ready = hk.ReadyTriggers(121, 25);
			BombardierAction action = BombardierRules.DecideAction(hasLiveGasBomb: false, hasDyingRevivingBomb: false, hasAnyDyingGasBomb: false, ready);
			bool summoned = false;
			if (action == BombardierAction.Summon && hk.TryConsumeTrigger(121, 25))
			{
				summons++;
				summoned = true;
			}
			if (change != current - previous)
			{
				yield return $"round242: Hunter Killer {previous}->{current} actual change expected {current - previous}, got {change}";
			}
			if (summons != expectedSummons[i - 1])
			{
				yield return $"round242: Hunter Killer {previous}->{current} expected {expectedSummons[i - 1]} summons, got {summons} (ready={ready}, progress={hk.ProgressHp})";
			}
			if (hk.ProgressHp != expectedProgress[i - 1])
			{
				yield return $"round242: Hunter Killer {previous}->{current} expected progress {expectedProgress[i - 1]} HP, got {hk.ProgressHp}";
			}
			if (current == 84 && summoned)
			{
				yield return "round242: 84/121 (30.6% lost) must not summon a second bomb";
			}
		}

		// 2) 精确阈值：120 血 30 次 1 点、300 血 75 次、84 血 21 次、121 血 31 次；整数 HP 进度不得因 decimal 累计晚 1 点。
		foreach ((int maxHp, int amountPercent, int expectedStep) in new[] { (120, 25, 30), (300, 25, 75), (84, 25, 21), (121, 25, 31) })
		{
			var threshold = default(BombardierChargeState);
			int first = -1;
			for (int step = 1; step <= expectedStep + 2; step++)
			{
				threshold.Observe(maxHp, maxHp - step, -1m);
				if (first < 0 && threshold.ReadyTriggers(maxHp, amountPercent) > 0)
				{
					first = step;
				}
			}
			if (first != expectedStep)
			{
				yield return $"round242: {maxHp} HP with 1-damage steps should reach {amountPercent}% at step {expectedStep}, got {first} (progress={threshold.ProgressHp})";
			}
		}

		// 3) 0.1.54：单次 100→50 虽可兑现 2 段，但一次只兑现 1 段并丢弃多出的整段（不保留 25 HP 欠账）；回血 50→80 后净缺口只剩 20，再掉 1 点不得二召。
		var healCancel = default(BombardierChargeState);
		_ = healCancel.Observe(100, 50, -50m);
		if (healCancel.ReadyTriggers(100, 25) != 2 || !healCancel.TryConsumeTrigger(100, 25) || healCancel.ProgressHp != 0m || healCancel.ReadyTriggers(100, 25) != 0)
		{
			yield return $"round242: 100->50 should have 2 ready triggers, consume one must discard overflow and leave 0 HP, got progress={healCancel.ProgressHp} ready={healCancel.ReadyTriggers(100, 25)}";
		}
		decimal healChange = healCancel.Observe(100, 80, 30m);
		if (healChange != 30m || healCancel.ProgressHp != 0m || healCancel.ReadyTriggers(100, 25) != 0)
		{
			yield return $"round242: heal 50->80 must roll back banked second trigger, got change={healChange} progress={healCancel.ProgressHp} ready={healCancel.ReadyTriggers(100, 25)}";
		}
		_ = healCancel.Observe(100, 79, -1m);
		if (healCancel.ProgressHp != 1m || healCancel.ReadyTriggers(100, 25) != 0)
		{
			yield return $"round242: 1 damage after heal to 80 (net 21% lost) must not trigger, got progress={healCancel.ProgressHp} ready={healCancel.ReadyTriggers(100, 25)}";
		}

		// 4) 余量回退：100→72 召 1 只后只余 3 HP（不足 25 的一段）；回血 72→76 使净缺口 28→24，余量随之回退到 0；
		//    之后必须重新累计满 25 点净掉血才会再召，回血后的 24 点缺口不得触发。
		var partialHeal = default(BombardierChargeState);
		_ = partialHeal.Observe(100, 72, -28m);
		_ = partialHeal.TryConsumeTrigger(100, 25);
		if (partialHeal.ProgressHp != 3m || partialHeal.ReadyTriggers(100, 25) != 0)
		{
			yield return $"round242: 100->72 after consume should retain only 3 HP remainder, got {partialHeal.ProgressHp}";
		}
		_ = partialHeal.Observe(100, 76, 4m);
		if (partialHeal.ProgressHp != 0m || partialHeal.ReadyTriggers(100, 25) != 0)
		{
			yield return $"round242: heal 72->76 (missing 28->24) must roll back 3 HP remainder to 0, got progress={partialHeal.ProgressHp}";
		}
		_ = partialHeal.Observe(100, 52, -24m);
		if (partialHeal.ProgressHp != 24m || partialHeal.ReadyTriggers(100, 25) != 0)
		{
			yield return $"round242: 24 damage after heal should only reach 24/25 progress, got progress={partialHeal.ProgressHp} ready={partialHeal.ReadyTriggers(100, 25)}";
		}
		_ = partialHeal.Observe(100, 51, -1m);
		if (partialHeal.ProgressHp != 25m || partialHeal.ReadyTriggers(100, 25) != 1)
		{
			yield return $"round242: another 1 damage should fill the 25 HP band after heal, got progress={partialHeal.ProgressHp}";
		}

		// 5) 不是固定档位一次性：回满血后再掉 25% 仍可再次触发。
		var repeat = default(BombardierChargeState);
		_ = repeat.Observe(100, 75, -25m);
		if (!repeat.TryConsumeTrigger(100, 25))
		{
			yield return "round242: first 25% loss should produce a trigger";
		}
		_ = repeat.Observe(100, 100, 25m);
		if (repeat.ProgressHp != 0m || repeat.ReadyTriggers(100, 25) != 0)
		{
			yield return "round242: heal to full must clear progress and readiness";
		}
		_ = repeat.Observe(100, 75, -25m);
		if (repeat.ReadyTriggers(100, 25) != 1)
		{
			yield return "round242: losing 25% again after healing to full must be able to trigger again";
		}

		// 6) GainMaxHp + Heal（SoulEater）：上限 +20 且回血 +20 时实际缺口不变（76/100→96/120 仍缺 24），旧进度应保持 24 HP，而不是被当成净回血扣掉。
		var soulEater = default(BombardierChargeState);
		_ = soulEater.Observe(100, 76, -24m);
		decimal soulChange = soulEater.Observe(120, 96, 20m);
		if (soulChange != 20m || soulEater.ProgressHp != 24m || soulEater.ReadyTriggers(120, 25) != 0)
		{
			yield return $"round242: GainMaxHp(+20)+Heal(20) at 76/100 should keep 24 HP progress (not reduce it), got change={soulChange} progress={soulEater.ProgressHp} ready={soulEater.ReadyTriggers(120, 25)}";
		}
		_ = soulEater.Observe(120, 90, -6m);
		if (soulEater.ProgressHp != 30m || soulEater.ReadyTriggers(120, 25) != 1)
		{
			yield return $"round242: after max/current 96/120, 6 more loss should reach 30 HP (25% of 120), got progress={soulEater.ProgressHp}";
		}
		var fullGain = default(BombardierChargeState);
		_ = fullGain.Observe(100, 80, -20m);
		_ = fullGain.Observe(120, 100, 20m);
		if (fullGain.ProgressHp != 20m || fullGain.ReadyTriggers(120, 25) != 0)
		{
			yield return $"round242: 80/100 -> 100/120 should keep 20 HP progress, got {fullGain.ProgressHp}";
		}
		_ = fullGain.Observe(120, 90, -10m);
		if (fullGain.ReadyTriggers(120, 25) != 1)
		{
			yield return "round242: 20 HP progress + 10 damage at max 120 should reach 30 HP threshold";
		}

		// 7) 纯回血按实际缺口回退；上限下降使缺口缩小时清掉幽灵进度。
		var pureHeal = default(BombardierChargeState);
		_ = pureHeal.Observe(100, 76, -24m);
		decimal pureChange = pureHeal.Observe(100, 80, 4m);
		if (pureChange != 4m || pureHeal.ProgressHp != 20m)
		{
			yield return $"round242: pure heal 76->80 should reduce progress 24->20, got change={pureChange} progress={pureHeal.ProgressHp}";
		}
		var maxDrop = default(BombardierChargeState);
		_ = maxDrop.Observe(100, 80, -20m);
		decimal dropChange = maxDrop.Observe(80, 80, 0m);
		if (dropChange != 0m || maxDrop.ProgressHp != 0m || maxDrop.ReadyTriggers(80, 25) != 0)
		{
			yield return $"round242: max HP drop 100->80 at current 80 must clear ghost progress, got change={dropChange} progress={maxDrop.ProgressHp}";
		}
		_ = maxDrop.Observe(80, 79, -1m);
		if (maxDrop.ProgressHp != 1m || maxDrop.ReadyTriggers(80, 25) != 0)
		{
			yield return "round242: 1 damage at full 80/80 must give only 1 HP progress";
		}

		// 8) 大伤害跨多段（0.1.54）：100→50 可兑现 2 次，但一次事件只召 1 只，多出的整段丢弃，只余不足一段的 0 HP；
		//    后续必须重新累计 25 点才可再召；RefundTrigger 只退本次消费的 1 段，不恢复已丢弃的溢出段。
		var burst = default(BombardierChargeState);
		_ = burst.Observe(100, 50, -50m);
		if (burst.ReadyTriggers(100, 25) != 2 || !burst.TryConsumeTrigger(100, 25) || burst.ProgressHp != 0m)
		{
			yield return $"round242: 100->50 should leave 0 HP progress after one summon (overflow discarded), got {burst.ProgressHp}";
		}
		_ = burst.Observe(100, 45, -5m);
		if (burst.ProgressHp != 5m || burst.ReadyTriggers(100, 25) != 0)
		{
			yield return "round242: 5 damage after burst must not make a second trigger ready";
		}
		_ = burst.Observe(100, 25, -20m);
		if (burst.ProgressHp != 25m || burst.ReadyTriggers(100, 25) != 1)
		{
			yield return "round242: 20 more damage after burst should fill a fresh 25 HP band";
		}
		_ = burst.TryConsumeTrigger(100, 25);
		burst.RefundTrigger(100, 25);
		if (burst.ProgressHp != 25m || burst.ReadyTriggers(100, 25) != 1)
		{
			yield return "round242: RefundTrigger should restore exactly the consumed band, not discarded overflow";
		}
		var burstRefund = default(BombardierChargeState);
		_ = burstRefund.Observe(100, 50, -50m);
		_ = burstRefund.TryConsumeTrigger(100, 25);
		burstRefund.RefundTrigger(100, 25);
		if (burstRefund.ProgressHp != 25m || burstRefund.ReadyTriggers(100, 25) != 1)
		{
			yield return $"round242: refund after a multi-band burst should restore only one band (25), not overflow (50), got {burstRefund.ProgressHp}";
		}

		// 9) 占位/复活炸弹行动矩阵保持不变。
		if (BombardierRules.DecideAction(true, false, false, 1) != BombardierAction.Wait
			|| BombardierRules.DecideAction(false, true, true, 1) != BombardierAction.BuffDyingBombs
			|| BombardierRules.DecideAction(false, false, true, 1) != BombardierAction.Wait
			|| BombardierRules.DecideAction(false, false, false, 0) != BombardierAction.None)
		{
			yield return "round242: BombardierRules.DecideAction occupancy/revive matrix changed";
		}

		// 10) 读档/重连/重新施加：新实例从 0 开始，不追溯旧血量；首次事件是回血时不猜测旧血。
		var loaded = default(BombardierChargeState);
		_ = loaded.Observe(121, 59, -1m);
		if (loaded.ProgressHp != 1m || loaded.ReadyTriggers(121, 25) != 0)
		{
			yield return $"round242: loaded fresh state at 60->59 should carry only 1 new HP, got {loaded.ProgressHp}";
		}
		_ = loaded.Observe(121, 30, -29m);
		if (loaded.ProgressHp != 30m || loaded.ReadyTriggers(121, 25) != 0)
		{
			yield return "round242: 30 new HP loss after load is below 30.25, must not trigger";
		}
		_ = loaded.Observe(121, 29, -1m);
		if (loaded.ProgressHp != 31m || loaded.ReadyTriggers(121, 25) != 1)
		{
			yield return "round242: fresh 31 HP loss after load should trigger";
		}
		var loadedHeal = default(BombardierChargeState);
		decimal firstHeal = loadedHeal.Observe(100, 80, 10m);
		if (firstHeal != 0m || loadedHeal.ProgressHp != 0m)
		{
			yield return $"round242: first event after load as heal must be conservative no-op, got change={firstHeal} progress={loadedHeal.ProgressHp}";
		}

		// 11) Amount 变化（25%→15%）：按当前阈值计算，进度保留；25 HP 在 15% 下只可兑现 1 次，扣 15 余 10。
		var amountChanged = default(BombardierChargeState);
		_ = amountChanged.Observe(100, 80, -20m);
		_ = amountChanged.Observe(100, 75, -5m);
		if (amountChanged.ReadyTriggers(100, 15) != 1 || !amountChanged.TryConsumeTrigger(100, 15) || amountChanged.ProgressHp != 10m)
		{
			yield return $"round242: Amount 25->15 at 25 HP should consume 15 leaving 10, got progress={amountChanged.ProgressHp}";
		}

		// 12) 结构：进度必须是值类型实例字段；使用实际 HP 点数/缺口回退，不得回到 0.1.51 固定档位或 0.1.52 的待结算欠账。
		FieldInfo? stateField = typeof(BombardierEnemyPower).GetField("_state", BindingFlags.Instance | BindingFlags.NonPublic);
		if (stateField == null || stateField.FieldType != typeof(BombardierChargeState) || !stateField.FieldType.IsValueType || stateField.IsStatic)
		{
			yield return "round242: BombardierEnemyPower must hold a per-instance value-type BombardierChargeState _state";
		}
		string root = FindPackageDirectory();
		string rulesSource = File.ReadAllText(Path.Combine(root, "src", "EnemyHexes", "BombardierRules.cs"));
		string powerSource = File.ReadAllText(Path.Combine(root, "src", "EnemyHexes", "BombardierEnemyHex.cs"));
		foreach (string marker in new[]
		{
			"internal struct BombardierChargeState",
			"private decimal _progressHp;",
			"internal decimal Observe(decimal maxHp, decimal currentHp, decimal delta)",
			"internal decimal Observe(decimal maxHp, decimal currentHp, decimal delta, bool accumulateDamage)",
			"if (accumulateDamage)",
			"_progressHp += previousRaw - cur;",
			"_progressHp %= threshold;",
			"CapBelowThreshold",
			"oldMissing > newMissing",
			"_progressHp = Math.Max(0m, _progressHp - (oldMissing - newMissing));",
			"TryConsumeTrigger",
			"RefundTrigger",
			"ReadyTriggers",
			"ThresholdHp",
			"DecideAction"
		})
		{
			if (!rulesSource.Contains(marker, StringComparison.Ordinal))
			{
				yield return $"round242: BombardierRules source missing net-progress marker {marker}";
			}
		}
		foreach (string forbidden in new[] { "CrossedMilestones", "AccountedMilestones", "_accounted", "_pending", "TryConsumePending", "RefundPending" })
		{
			if (rulesSource.Contains(forbidden, StringComparison.Ordinal) || powerSource.Contains(forbidden, StringComparison.Ordinal))
			{
				yield return $"round242: old fixed/pending symbol still present: {forbidden}";
			}
		}
		foreach (string marker in new[]
		{
			"_state.Observe(",
			"bool accumulateDamage = !hasLiveGasBomb && (!hasAnyDyingGasBomb || onlyDyingReviving);",
			"_state.CapBelowThreshold(creature.MaxHp, Amount);",
			"炸弹占位中，本次掉血不计入下一段累计；",
			"_state.ReadyTriggers(",
			"_state.TryConsumeTrigger(",
			"_state.RefundTrigger(",
			"actualChange < 0m",
			"实际掉血",
			"实际回血",
			"治疗请求",
			"BombardierRules.DecideAction",
			"private BombardierChargeState _state;"
		})
		{
			if (!powerSource.Contains(marker, StringComparison.Ordinal))
			{
				yield return $"round242: BombardierEnemyHex source missing net-progress/log marker {marker}";
			}
		}
		if (powerSource.Contains("(creature.MaxHp - creature.CurrentHp) * 100m / creature.MaxHp < Amount", StringComparison.Ordinal))
		{
			yield return "round242: old total-loss threshold condition returned; it re-summons inside the same band";
		}
		if (powerSource.Contains("if (delta >= 0m", StringComparison.Ordinal))
		{
			yield return "round242: early delta>=0 return would skip heal progress rollback";
		}
		Type? stateMachine = typeof(BombardierEnemyPower).GetNestedTypes(BindingFlags.NonPublic).FirstOrDefault(static type => type.Name.Contains("AfterCurrentHpChanged", StringComparison.Ordinal));
		MethodInfo? moveNext = stateMachine?.GetMethod("MoveNext", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
		MethodInfo? observeMethod = typeof(BombardierChargeState).GetMethod("Observe", BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(decimal), typeof(decimal), typeof(decimal), typeof(bool) }, null);
		MethodInfo? decideMethod = typeof(BombardierRules).GetMethod(nameof(BombardierRules.DecideAction), BindingFlags.Static | BindingFlags.NonPublic);
		MethodInfo? consumeMethod = typeof(BombardierChargeState).GetMethod("TryConsumeTrigger", BindingFlags.Instance | BindingFlags.NonPublic);
		MethodInfo? refundMethod = typeof(BombardierChargeState).GetMethod("RefundTrigger", BindingFlags.Instance | BindingFlags.NonPublic);
		MethodInfo? capMethod = typeof(BombardierChargeState).GetMethod("CapBelowThreshold", BindingFlags.Instance | BindingFlags.NonPublic);
		if (!IlCalls(moveNext, observeMethod) || !IlCalls(moveNext, capMethod) || !IlCalls(moveNext, decideMethod) || !IlCalls(moveNext, consumeMethod) || !IlCalls(moveNext, refundMethod))
		{
			yield return "round242: AfterCurrentHpChanged IL must call 4-arg Observe/CapBelowThreshold/DecideAction/TryConsumeTrigger/RefundTrigger";
		}
		string zhs = File.ReadAllText(Path.Combine(root, "assets", "localization", "zhs", "relics.json"));
		if (!zhs.Contains("bombardierRune.enemyDescription", StringComparison.Ordinal) || !zhs.Contains("50%", StringComparison.Ordinal) || !zhs.Contains("气态炸弹", StringComparison.Ordinal))
		{
			yield return "round242: zh localization for bombardierRune.enemyDescription changed unexpectedly";
		}
	}

	/// <summary>round244 回归：玩家实机复现——存活气态炸弹在场期间仍继续累计并保留多段待兑现欠账，清掉炸弹后每次 1 点小伤害都补召一只。
	/// 0.1.54 起：存活/普通死亡占位期间暂停掉血累计，每次兑现只保留不足下一段的余量（溢出整段丢弃）；待复活炸弹保留旧兼容累计与加生命上限。
	/// 仍满足原始要求：按累计掉血触发、非固定 25/50/75 一次性档位、同时最多一只、可反复触发、无每场硬上限。</summary>
	private static IEnumerable<string> CheckRound244Rules()
	{
		const int maxHp = 321;
		const int amount = 25;

		// 1) 实机时间线：321 血，首段 100 伤害召第 1 只（余 19.75）；炸弹存活时再掉 141，进度必须暂停；
		//    清掉炸弹后 6 点打击只到 25.75/80.25，绝不能立即召第 2 只；必须再累计满 80.25 才召。
		var live = default(BombardierChargeState);
		_ = live.Observe(maxHp, 221, -100m);
		if (live.ReadyTriggers(maxHp, amount) != 1 || !live.TryConsumeTrigger(maxHp, amount) || live.ProgressHp != 19.75m)
		{
			yield return $"round244: 321->221 first trigger should consume one band and leave 19.75 HP, got progress={live.ProgressHp} ready={live.ReadyTriggers(maxHp, amount)}";
		}
		_ = live.Observe(maxHp, 80, -141m, accumulateDamage: false);
		if (live.ProgressHp != 19.75m || live.ReadyTriggers(maxHp, amount) != 0)
		{
			yield return $"round244: 141 damage while gas bomb is alive must be paused (progress stays 19.75), got progress={live.ProgressHp} ready={live.ReadyTriggers(maxHp, amount)}";
		}
		live.CapBelowThreshold(maxHp, amount);
		if (live.ProgressHp != 19.75m)
		{
			yield return $"round244: CapBelowThreshold must keep sub-threshold remainder 19.75, got {live.ProgressHp}";
		}
		_ = live.Observe(maxHp, 74, -6m);
		if (live.ProgressHp != 25.75m || live.ReadyTriggers(maxHp, amount) != 0)
		{
			yield return $"round244: 6-point strike after killing the bomb must not re-summon (25.75/80.25), got progress={live.ProgressHp} ready={live.ReadyTriggers(maxHp, amount)}";
		}
		_ = live.Observe(maxHp, 20, -54m);
		if (live.ProgressHp != 79.75m || live.ReadyTriggers(maxHp, amount) != 0)
		{
			yield return $"round244: 54 more damage should stop one point short (79.75/80.25), got progress={live.ProgressHp} ready={live.ReadyTriggers(maxHp, amount)}";
		}
		_ = live.Observe(maxHp, 19, -1m);
		if (live.ProgressHp != 80.75m || live.ReadyTriggers(maxHp, amount) != 1 || !live.TryConsumeTrigger(maxHp, amount) || live.ProgressHp != 0.5m)
		{
			yield return $"round244: next 1 damage should fill the fresh band and summon once leaving 0.5 HP, got progress={live.ProgressHp} ready={live.ReadyTriggers(maxHp, amount)}";
		}

		// 2) 存活炸弹期间 120 次 1 点伤害全都不得累计；清掉炸弹后的第 1 点伤害只记 1 HP，不得直接补召。
		var chip = default(BombardierChargeState);
		for (int hp = maxHp - 1; hp >= 200; hp--)
		{
			_ = chip.Observe(maxHp, hp, -1m, accumulateDamage: false);
		}
		if (chip.ProgressHp != 0m || chip.ReadyTriggers(maxHp, amount) != 0)
		{
			yield return $"round244: 121 one-point hits while gas bomb is alive must not accumulate, got progress={chip.ProgressHp}";
		}
		_ = chip.Observe(maxHp, 199, -1m);
		if (chip.ProgressHp != 1m || chip.ReadyTriggers(maxHp, amount) != 0)
		{
			yield return $"round244: first 1-point hit after clearing the bomb must only carry 1 HP, got progress={chip.ProgressHp} ready={chip.ReadyTriggers(maxHp, amount)}";
		}

		// 3) 单次大伤害跨多段：321→80 有 241 HP（3 段），一次事件只召 1 只并丢弃溢出整段，只余 0.25 HP。
		var burst = default(BombardierChargeState);
		_ = burst.Observe(maxHp, 80, -241m);
		if (burst.ReadyTriggers(maxHp, amount) != 3 || !burst.TryConsumeTrigger(maxHp, amount) || burst.ProgressHp != 0.25m || burst.ReadyTriggers(maxHp, amount) != 0)
		{
			yield return $"round244: 321->80 burst must consume one of 3 bands and discard overflow, leaving 0.25 HP, got progress={burst.ProgressHp} ready={burst.ReadyTriggers(maxHp, amount)}";
		}
		_ = burst.Observe(maxHp, 79, -1m);
		if (burst.ProgressHp != 1.25m || burst.ReadyTriggers(maxHp, amount) != 0)
		{
			yield return $"round244: 1-point chip after burst must not trigger from discarded overflow, got progress={burst.ProgressHp}";
		}

		// 4) CapBelowThreshold：旧状态/异常路径遗留下多段欠账时，占位期间只保留不足一段的余量。
		var carried = default(BombardierChargeState);
		_ = carried.Observe(100, 30, -70m);
		if (carried.ReadyTriggers(100, 25) != 2)
		{
			yield return "round244: setup 100->30 should hold 2 bands";
		}
		carried.CapBelowThreshold(100, 25);
		if (carried.ProgressHp != 20m || carried.ReadyTriggers(100, 25) != 0)
		{
			yield return $"round244: CapBelowThreshold should drop 2 full bands and keep 20 HP remainder, got {carried.ProgressHp}";
		}

		// 5) 待复活（幻像/同生共死）炸弹占位期间保留旧兼容：允许继续累计，满段用于加生命上限，且同样不保留多段。
		var reviving = default(BombardierChargeState);
		_ = reviving.Observe(maxHp, 221, -100m);
		_ = reviving.TryConsumeTrigger(maxHp, amount);
		_ = reviving.Observe(maxHp, 80, -141m, accumulateDamage: true);
		if (reviving.ReadyTriggers(maxHp, amount) != 2 || !reviving.TryConsumeTrigger(maxHp, amount) || reviving.ProgressHp != 0.25m)
		{
			yield return $"round244: reviving-bomb path should keep accumulating (19.75+141=160.75, 2 ready) and consume one band leaving 0.25 HP, got progress={reviving.ProgressHp} ready={reviving.ReadyTriggers(maxHp, amount)}";
		}

		// 6) 仍可反复触发、不是固定 25/50/75 档位一次性：每次 27 点掉血在 27%、54%、81% 各触发 1 次，只留余量。
		var cycles = default(BombardierChargeState);
		int[] cycleHp = [100, 73, 46, 19];
		decimal[] cycleRemainders = [2m, 4m, 6m];
		int cycleSummons = 0;
		for (int i = 1; i < cycleHp.Length; i++)
		{
			_ = cycles.Observe(100, cycleHp[i], cycleHp[i] - cycleHp[i - 1]);
			bool consumed = cycles.ReadyTriggers(100, 25) >= 1 && cycles.TryConsumeTrigger(100, 25);
			if (!consumed || cycles.ProgressHp != cycleRemainders[i - 1] || cycles.ReadyTriggers(100, 25) != 0)
			{
				yield return $"round244: rolling cycle {i} at -27 HP should trigger once and leave {cycleRemainders[i - 1]} HP, got progress={cycles.ProgressHp} ready={cycles.ReadyTriggers(100, 25)}";
			}
			else
			{
				cycleSummons++;
			}
		}
		if (cycleSummons != 3)
		{
			yield return $"round244: expected 3 repeatable rolling summons at 27/54/81% lost, got {cycleSummons}";
		}

		// 7) 占位暂停期间回血仍会按净缺口回退余量（占位只暂停掉血累计，不冻结治疗回退）。
		var pausedHeal = default(BombardierChargeState);
		_ = pausedHeal.Observe(100, 72, -28m);
		_ = pausedHeal.TryConsumeTrigger(100, 25);
		_ = pausedHeal.Observe(100, 60, -12m, accumulateDamage: false);
		if (pausedHeal.ProgressHp != 3m)
		{
			yield return $"round244: paused 12 damage must keep 3 HP remainder, got {pausedHeal.ProgressHp}";
		}
		_ = pausedHeal.Observe(100, 64, 4m);
		if (pausedHeal.ProgressHp != 0m)
		{
			yield return $"round244: healing 60->64 (missing 40->36) during pause must roll back remainder 3 to 0, got {pausedHeal.ProgressHp}";
		}

		// 8) 源码/IL：Power 必须把占位判定传给 4 参 Observe，并在暂停时夹紧进度；规则必须用 modulo 丢弃溢出整段；旧 3 参重载保留。
		MethodInfo? observe4 = typeof(BombardierChargeState).GetMethod("Observe", BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(decimal), typeof(decimal), typeof(decimal), typeof(bool) }, null);
		MethodInfo? observe3 = typeof(BombardierChargeState).GetMethod("Observe", BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(decimal), typeof(decimal), typeof(decimal) }, null);
		MethodInfo? cap = typeof(BombardierChargeState).GetMethod("CapBelowThreshold", BindingFlags.Instance | BindingFlags.NonPublic);
		Type? stateMachine = typeof(BombardierEnemyPower).GetNestedTypes(BindingFlags.NonPublic).FirstOrDefault(static type => type.Name.Contains("AfterCurrentHpChanged", StringComparison.Ordinal));
		MethodInfo? moveNext = stateMachine?.GetMethod("MoveNext", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
		if (observe4 == null || observe3 == null || cap == null || moveNext == null)
		{
			yield return "round244: missing Observe(..., bool) / legacy Observe / CapBelowThreshold / AfterCurrentHpChanged state machine";
		}
		else
		{
			bool callsObserve4 = false;
			bool callsCap = false;
			byte[]? il = moveNext.GetMethodBody()?.GetILAsByteArray();
			if (il != null)
			{
				for (int i = 0; i <= il.Length - 5; i++)
				{
					if (il[i] is not (0x28 or 0x6F))
					{
						continue;
					}
					int token = BitConverter.ToInt32(il, i + 1);
					try
					{
						MethodBase? called = moveNext.Module.ResolveMethod(token);
						if (called != null && called.Module == observe4.Module && called.MetadataToken == observe4.MetadataToken)
						{
							callsObserve4 = true;
						}
						if (called != null && called.Module == cap.Module && called.MetadataToken == cap.MetadataToken)
						{
							callsCap = true;
						}
					}
					catch (ArgumentException)
					{
					}
				}
			}
			if (!callsObserve4 || !callsCap)
			{
				yield return "round244: AfterCurrentHpChanged IL must call 4-arg Observe and CapBelowThreshold";
			}
		}
		string root = FindPackageDirectory();
		string rulesSource = File.ReadAllText(Path.Combine(root, "src", "EnemyHexes", "BombardierRules.cs"));
		string powerSource = File.ReadAllText(Path.Combine(root, "src", "EnemyHexes", "BombardierEnemyHex.cs"));
		foreach (string marker in new[] { "if (accumulateDamage)", "_progressHp %= threshold;", "internal void CapBelowThreshold" })
		{
			if (!rulesSource.Contains(marker, StringComparison.Ordinal))
			{
				yield return $"round244: BombardierRules source missing marker {marker}";
			}
		}
		foreach (string marker in new[] { "bool accumulateDamage = !hasLiveGasBomb && (!hasAnyDyingGasBomb || onlyDyingReviving);", "_state.Observe(creature.MaxHp, creature.CurrentHp, delta, accumulateDamage);", "_state.CapBelowThreshold(creature.MaxHp, Amount);", "炸弹占位中，本次掉血不计入下一段累计；" })
		{
			if (!powerSource.Contains(marker, StringComparison.Ordinal))
			{
				yield return $"round244: BombardierEnemyHex source missing marker {marker}";
			}
		}
		if (rulesSource.Contains("_progressHp -= threshold;", StringComparison.Ordinal))
		{
			yield return "round244: old subtract-one-band consume returned; it banks overflow as repeated summons";
		}
	}

	/// <summary>round227 数值回归：超前消费 5 次、机械动力金/故障机器人、压片战争 2 点、农夫乐事随机一半与奖励至多 2 张。</summary>
	private static IEnumerable<string> CheckRound227Rules()
	{
		if (RzdiyHex043Rune.PurchaseLimit != 5)
		{
			yield return $"round227: 043 purchase limit expected 5, got {RzdiyHex043Rune.PurchaseLimit}";
		}

		if (RzdiyHex051Rune.MaxHpPerRemovedCard != 2m)
		{
			yield return $"round227: 051 max HP per removed card expected 2, got {RzdiyHex051Rune.MaxHpPerRemovedCard}";
		}

		PlayerRuneRegistration[] registrations = HextechInternals.GetPlayerRuneRegistrations().ToArray();
		(Type Type, HextechRarityTier Rarity, PlayerRuneCharacterPool? Pool)[] expectedRegistrations =
		[
			(typeof(RzdiyHex043Rune), HextechRarityTier.Prismatic, null),
			(typeof(RzdiyHex049Rune), HextechRarityTier.Gold, PlayerRuneCharacterPool.Defect),
			(typeof(RzdiyHex051Rune), HextechRarityTier.Gold, null),
			(typeof(RzdiyHex052Rune), HextechRarityTier.Gold, null)
		];
		foreach ((Type type, HextechRarityTier rarity, PlayerRuneCharacterPool? pool) in expectedRegistrations)
		{
			PlayerRuneRegistration? found = registrations.Where(registration => registration.Type == type).Cast<PlayerRuneRegistration?>().FirstOrDefault();
			if (found is not { } registration)
			{
				yield return $"round227: {type.Name} is not registered";
				continue;
			}

			if (registration.Rarity != rarity || registration.CharacterPool != pool)
			{
				yield return $"round227: {type.Name} expected {rarity}/{pool?.ToString() ?? "universal"}, got {registration.Rarity}/{registration.CharacterPool?.ToString() ?? "universal"}";
			}
		}

		(int Eligible, int Expected)[] pickupCases = [(0, 0), (1, 0), (2, 1), (3, 1), (4, 2), (5, 2), (10, 5)];
		foreach ((int eligible, int expected) in pickupCases)
		{
			int actual = RzdiyHex052Rune.PickupEnchantCount(eligible);
			if (actual != expected)
			{
				yield return $"round227: 052 pickup enchant count eligible={eligible}: expected {expected}, got {actual}";
			}
		}

		(int Eligible, int Expected)[] rewardCases = [(0, 0), (1, 1), (2, 2), (3, 2), (4, 2)];
		foreach ((int eligible, int expected) in rewardCases)
		{
			int actual = RzdiyHex052Rune.RewardEnchantCount(eligible);
			if (actual != expected)
			{
				yield return $"round227: 052 reward enchant count eligible={eligible}: expected {expected}, got {actual}";
			}
		}
	}
	/// <summary>均匀抽取回归：没有固定首位/骨头优先；动态剔除已持有后仍补满且不重复；池空与越界有明确行为。</summary>
	private static IEnumerable<string> CheckUniformDraw()
	{
		string[] bonesFirst = ["bones", "b", "c", "d", "e", "f", "g", "h"];
		string[] bonesLast = ["a", "b", "c", "d", "e", "f", "g", "bones"];
		(string Label, string[] Pool, string Salt)[] layouts = [("bones-first", bonesFirst, "a"), ("bones-last", bonesLast, "b")];
		foreach ((string label, string[] pool, string salt) in layouts)
		{
			const int samples = 6000;
			const int drawCount = 4;
			Dictionary<string, int> picks = pool.ToDictionary(static item => item, static _ => 0, StringComparer.Ordinal);
			Dictionary<string, int> firsts = pool.ToDictionary(static item => item, static _ => 0, StringComparer.Ordinal);
			for (int seed = 0; seed < samples; seed++)
			{
				UniformDraw<string> draw = new(pool, (count, pick) => HextechStableRandom.IndexFromRawParts(count, "uniform-draw-8", salt, seed.ToString(), pick.ToString()));
				List<string> picked = [];
				while (picked.Count < drawCount && draw.TryPick(static _ => false, out string item))
				{
					picked.Add(item);
				}

				if (picked.Count != drawCount || picked.Distinct(StringComparer.Ordinal).Count() != drawCount)
				{
					yield return $"uniform draw {label} seed {seed}: expected {drawCount} distinct, got [{string.Join(", ", picked)}]";
					yield break;
				}

				foreach (string item in picked)
				{
					picks[item]++;
				}
				firsts[picked[0]]++;
			}

			double expectedPickRate = drawCount / (double)pool.Length;
			double expectedFirstRate = 1.0 / pool.Length;
			foreach (string item in pool)
			{
				double pickRate = picks[item] / (double)samples;
				double firstRate = firsts[item] / (double)samples;
				if (Math.Abs(pickRate - expectedPickRate) > 0.03)
				{
					yield return $"uniform draw {label} item {item}: pick rate {pickRate:P2} differs from {expectedPickRate:P2}";
				}
				if (Math.Abs(firstRate - expectedFirstRate) > 0.02)
				{
					yield return $"uniform draw {label} item {item}: first rate {firstRate:P2} differs from {expectedFirstRate:P2}";
				}
			}
		}

		{
			const int samples = 6000;
			const int drawCount = 4;
			string[] pool = [.. Enumerable.Range(0, 28).Select(static i => $"relic-{i:D2}"), "bones"];
			Dictionary<string, int> picks = pool.ToDictionary(static item => item, static _ => 0, StringComparer.Ordinal);
			Dictionary<string, int> firsts = pool.ToDictionary(static item => item, static _ => 0, StringComparer.Ordinal);
			for (int seed = 0; seed < samples; seed++)
			{
				UniformDraw<string> draw = new(pool, (count, pick) => HextechStableRandom.IndexFromRawParts(count, "uniform-draw-29", seed.ToString(), pick.ToString()));
				List<string> picked = [];
				while (picked.Count < drawCount && draw.TryPick(static _ => false, out string item))
				{
					picked.Add(item);
				}

				if (picked.Count != drawCount || picked.Distinct(StringComparer.Ordinal).Count() != drawCount)
				{
					yield return $"uniform draw 29 seed {seed}: expected {drawCount} distinct, got [{string.Join(", ", picked)}]";
					yield break;
				}

				foreach (string item in picked)
				{
					picks[item]++;
				}
				firsts[picked[0]]++;
			}

			double expectedPickRate = drawCount / (double)pool.Length;
			double expectedFirstRate = 1.0 / pool.Length;
			foreach (string item in pool)
			{
				double pickRate = picks[item] / (double)samples;
				double firstRate = firsts[item] / (double)samples;
				if (Math.Abs(pickRate - expectedPickRate) > 0.015)
				{
					yield return $"uniform draw 29 item {item}: pick rate {pickRate:P2} differs from {expectedPickRate:P2}";
				}
				if (Math.Abs(firstRate - expectedFirstRate) > 0.008)
				{
					yield return $"uniform draw 29 item {item}: first rate {firstRate:P2} differs from {expectedFirstRate:P2}";
				}
			}
		}

		{
			string[] pool = ["bones", "capsule", "a", "b", "c", "d"];
			HashSet<string> owned = new(StringComparer.Ordinal);
			List<string> direct = [];
			List<(int Remaining, int Pick)> calls = [];
			UniformDraw<string> draw = new(pool, (count, pick) =>
			{
				calls.Add((count, pick));
				return 0;
			});
			while (direct.Count < 4 && draw.TryPick(owned.Contains, out string item))
			{
				direct.Add(item);
				owned.Add(item);
				if (item == "bones")
				{
					// 模拟「涅奥的骨头」在两次直接发放之间又发了一件池中遗物。
					owned.Add("a");
				}
			}

			string expectedDirect = "bones,capsule,b,c";
			if (string.Join(",", direct) != expectedDirect)
			{
				yield return $"uniform draw skip scenario: expected {expectedDirect}, got {string.Join(",", direct)}";
			}
			string actualCalls = string.Join(",", calls.Select(static call => $"{call.Remaining}:{call.Pick}"));
			if (actualCalls != "6:0,4:1,3:2,2:3")
			{
				yield return $"uniform draw skip scenario: picker did not see the shrunk pool: {actualCalls}";
			}
			if (draw.PickCount != 4 || draw.RemainingCount != 1)
			{
				yield return $"uniform draw skip scenario: pickCount={draw.PickCount}, remaining={draw.RemainingCount}";
			}
		}

		{
			UniformDraw<string> small = new(["x", "y"], (count, pick) => 0);
			List<string> picked = [];
			while (picked.Count < 4 && small.TryPick(static _ => false, out string item))
			{
				picked.Add(item);
			}
			if (string.Join(",", picked) != "x,y" || small.PickCount != 2 || small.RemainingCount != 0 || small.TryPick(static _ => false, out _))
			{
				yield return $"uniform draw exhaustion: got [{string.Join(",", picked)}], picks={small.PickCount}, remaining={small.RemainingCount}";
			}

			UniformDraw<string> empty = new([], (count, pick) => 0);
			if (empty.TryPick(static _ => false, out _))
			{
				yield return "uniform draw empty pool should not pick";
			}

			UniformDraw<string> bad = new(["x"], (count, pick) => 7);
			bool threw = false;
			try
			{
				bad.TryPick(static _ => false, out _);
			}
			catch (InvalidOperationException)
			{
				threw = true;
			}
			if (!threw)
			{
				yield return "uniform draw out-of-range picker should throw";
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

	/// <summary>离线测试进程不跑本体 OneTimeInitialization；显式构造本体与两个模组的模型，供卡池/角色查询使用。</summary>
	private static void EnsureTestModelDb()
	{
		Assembly[] modAssemblies = [typeof(ModEntry).Assembly, Assembly.Load("HextechRunes")];
		Type[] modelTypes = AbstractModelSubtypes.All
			.Concat(modAssemblies.SelectMany(static assembly => assembly.GetTypes()))
			.Where(static type => !type.IsAbstract && !type.IsInterface && !type.IsGenericTypeDefinition && typeof(AbstractModel).IsAssignableFrom(type) && type.GetConstructor(Type.EmptyTypes) != null)
			.Distinct()
			.ToArray();
		if (!ModelDb.Contains(typeof(EventCardPool)))
		{
			ModelDb.Init(modelTypes);
		}

		// 离线 RunState.CreateForTest 会读 ModelDb.AllAbstractModelSubtypes；普通进程里 ModManager 未初始化，显式填缓存。
		FieldInfo? cache = typeof(ModelDb).GetField("_allAbstractModelSubtypes", BindingFlags.Static | BindingFlags.NonPublic);
		if (cache?.GetValue(null) == null)
		{
			cache?.SetValue(null, modelTypes);
		}
	}

	private static string FindSnapshotDirectory([CallerFilePath] string sourceFile = "")
	{
		return Path.Combine(Path.GetDirectoryName(sourceFile)!, "snapshots");
	}

	private static string FindPackageDirectory([CallerFilePath] string sourceFile = "")
	{
		return Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourceFile)!, "..", ".."));
	}
}
