using System.Reflection;
using Godot;
using HarmonyLib;
using HextechRunesrzdiy180;

namespace HextechRunes;

/// <summary>
/// 敌方海克斯预览行的稀有度胶囊修复（2026-12-19，敌方「强力护盾」棱彩却显示黄金）。
/// 官方 HextechRunes 的 HextechRuneSelectionScreen.AddEnemyPreviewTextColumn 调用无参 CreateRarityPill()，
/// 它取的是本局玩家选项的 _rarityKey，不是该敌方海克斯的注册 Rarity。这里用反射 Harmony：
/// AddEnemyPreviewTextColumn 前设置当前的 MonsterHexKind，无参 CreateRarityPill 的 prefix 改用
/// MonsterHexCatalog.GetMonsterHexRarity(hex) 的 rarity 调静态 CreateRarityPill(string)，原方法保留退回。
/// 官方程式集不改；只在我们模组运行时生效。
/// </summary>
internal static class PackEnemyHexRarityDisplayFix
{
	[ThreadStatic] private static object? _currentMonsterHex;
	private static MethodInfo? _getMonsterHexRarity;
	private static MethodInfo? _createPillFromKey;

	internal static void Apply(Harmony harmony)
	{
		Assembly baseAsm = typeof(HextechRelicBase).Assembly;
		Type? screenType = baseAsm.GetType("HextechRunes.HextechRuneSelectionScreen");
		const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
		MethodInfo? addColumn = screenType?.GetMethods(All).FirstOrDefault(static m => m.Name == "AddEnemyPreviewTextColumn" && m.GetParameters().Length == 3);
		MethodInfo? createPill = screenType?.GetMethods(All).FirstOrDefault(static m => m.Name == "CreateRarityPill" && !m.IsStatic && m.GetParameters().Length == 0);
		MethodInfo? createPillFromKey = screenType?.GetMethods(All).FirstOrDefault(static m => m.Name == "CreateRarityPill" && m.IsStatic && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType == typeof(string));
		Type? catalog = baseAsm.GetType("HextechRunes.MonsterHexCatalog");
		MethodInfo? getRarity = catalog?.GetMethods(All).FirstOrDefault(static m => m.Name == "GetMonsterHexRarity" && m.GetParameters().Length == 1);
		if (addColumn == null || createPill == null || createPillFromKey == null || getRarity == null)
		{
			PackLog.Warn("EnemyRarityDisplay", $"Selection UI hooks not found (add={addColumn != null}, pill={createPill != null}, pillFromKey={createPillFromKey != null}, rarity={getRarity != null}); enemy rarity pill fix skipped.");
			return;
		}
		_getMonsterHexRarity = getRarity;
		_createPillFromKey = createPillFromKey;
		harmony.Patch(addColumn,
			prefix: new HarmonyMethod(typeof(PackEnemyHexRarityDisplayFix).GetMethod(nameof(BeforeAddEnemyPreviewTextColumn), BindingFlags.Static | BindingFlags.NonPublic)!),
			postfix: new HarmonyMethod(typeof(PackEnemyHexRarityDisplayFix).GetMethod(nameof(AfterAddEnemyPreviewTextColumn), BindingFlags.Static | BindingFlags.NonPublic)!));
		harmony.Patch(createPill, prefix: new HarmonyMethod(typeof(PackEnemyHexRarityDisplayFix).GetMethod(nameof(BeforeCreateRarityPill), BindingFlags.Static | BindingFlags.NonPublic)!));
		PackLog.Info("EnemyRarityDisplay", "Installed per-enemy rarity pill source (MonsterHexCatalog.GetMonsterHexRarity) for HextechRuneSelectionScreen.EnemyPreview.");
	}

	private static void BeforeAddEnemyPreviewTextColumn(object __instance, object[] __args)
	{
		_currentMonsterHex = __args.Length > 1 ? __args[1] : null;
	}

	private static void AfterAddEnemyPreviewTextColumn(object __instance)
	{
		_currentMonsterHex = null;
	}

	private static bool BeforeCreateRarityPill(ref Control __result)
	{
		object? hex = _currentMonsterHex;
		if (hex == null || _getMonsterHexRarity == null || _createPillFromKey == null)
		{
			return true;
		}

		try
		{
			object? rarity = _getMonsterHexRarity.Invoke(null, [hex]);
			string rarityKey = rarity?.ToString() switch
			{
				"Silver" => "SILVER",
				"Prismatic" => "PRISMATIC",
				_ => "GOLD"
			};
			__result = (Control)_createPillFromKey.Invoke(null, [rarityKey])!;
			return false;
		}
		catch (Exception ex)
		{
			PackLog.Warn("EnemyRarityDisplay", $"Per-enemy rarity pill fallback to original: {ex.GetType().Name}: {ex.Message}");
			return true;
		}
	}
}
