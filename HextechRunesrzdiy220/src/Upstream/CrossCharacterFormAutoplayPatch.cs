using System.Runtime.CompilerServices;

namespace HextechRunesrzdiy220;

/// <summary>
/// 跨角色拿到本体的「升级：XX形态」符文后，战斗开始不会自动打出形态牌：
/// AutoPlayFormsAtCombatStartRuneBase.PlayFormsOnFirstPlayerTurnAsync 用 IsAvailableForCharacter(Owner) 当闸门，
/// 跨角色（棱光残块等）获得的持有者角色不符 → 直接 return。角色守卫扫描特意跳过 *Available*（候选池要看原版可用性），
/// 所以这里只给本体 6 个形态符文的 IsAvailableForCharacter 加一个后置：
/// 「玩家已经持有该符文 且 有跨角色解锁来源」时放行——候选池筛选时是规范模型/未持有，不受影响。
/// </summary>
[PackPatch("shared.cross-character-form-autoplay", "跨角色获得的本体「升级：XX形态」符文开局自动打出",
	Hexes = [typeof(RzdiyHex081Rune), typeof(RzdiyHex082Rune), typeof(RzdiyHex083Rune), typeof(RzdiyHex068Rune), typeof(RzdiyHex093Rune)])]
internal static class CrossCharacterFormAutoplayPatch
{
	private const BindingFlags DeclaredMembers = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

	private const string FormBaseName = "AutoPlayFormsAtCombatStartRuneBase`1";

	private static void Apply(Harmony harmony)
	{
		HarmonyMethod postfix = new(typeof(CrossCharacterFormAutoplayPatch), nameof(EnableOwnedFormRune));
		List<MethodInfo> targets = FindFormRuneAvailabilityOverrides().ToList();
		if (targets.Count == 0)
		{
			throw new InvalidOperationException("cross-character form autoplay: no AutoPlayFormsAtCombatStartRuneBase character-gate override found.");
		}

		List<string> failures = [];
		foreach (MethodInfo method in targets)
		{
			try
			{
				harmony.Patch(method, postfix: postfix);
				if (!PatchProcessor.GetPatchInfo(method).Postfixes.Any(static patch => patch.PatchMethod == typeof(CrossCharacterFormAutoplayPatch).GetMethod(nameof(EnableOwnedFormRune), BindingFlags.Static | BindingFlags.NonPublic)))
				{
					failures.Add($"{Describe(method)} (postfix not present)");
				}
			}
			catch (Exception ex)
			{
				failures.Add($"{Describe(method)} ({ex.GetType().Name}: {ex.Message})");
			}
		}

		if (failures.Count > 0)
		{
			throw new InvalidOperationException($"{failures.Count} cross-character form autoplay gate(s) not patched: {string.Join("; ", failures)}");
		}

		PackLog.Info("CrossCharacter", $"Patched {targets.Count} form-rune character gate(s) for cross-character upgrade-form runes.");
	}

	// 本体 6 个形态符文（恶魔形态/回响形态/神话形态/死神形态/蛇形/虚空形态）都派生自 AutoPlayFormsAtCombatStartRuneBase<TCard>，
	// 各自的 IsAvailableForCharacter 是 protected override（非泛型、非 async，Harmony 可正常 patch）。
	private static IEnumerable<MethodInfo> FindFormRuneAvailabilityOverrides()
	{
		foreach (Type type in typeof(HextechRelicBase).Assembly.GetTypes())
		{
			if (!type.IsClass || type.IsGenericTypeDefinition)
			{
				continue;
			}

			bool isFormRune = false;
			for (Type? current = type.BaseType; current != null; current = current.BaseType)
			{
				if (current.IsGenericType && current.GetGenericTypeDefinition().Name == FormBaseName)
				{
					isFormRune = true;
					break;
				}
			}

			if (!isFormRune || type.GetMethod("IsAvailableForCharacter", DeclaredMembers) is not { IsAbstract: false } method)
			{
				continue;
			}

			yield return method;
		}
	}

	// 只对「已经持有该符文 + 有跨角色解锁来源」的玩家放行：
	//   - 候选池筛选时 relic 是规范模型（IsCanonical）或玩家还没持有 → 不改结果；
	//   - 开局自动打出的闸门用的是持有中的实例 → 放行。
	private static void EnableOwnedFormRune(RelicModel __instance, Player player, ref bool __result)
	{
		if (__result || __instance.IsCanonical || player == null)
		{
			return;
		}

		if (!CrossCharacterGuard.IsCrossCharacterUnlocked(player))
		{
			return;
		}

		if (player.Relics.Any(relic => relic.GetType() == __instance.GetType()))
		{
			__result = true;
		}
	}

	private static string Describe(MethodBase method) => $"{method.DeclaringType?.FullName}.{method.Name}";
}
