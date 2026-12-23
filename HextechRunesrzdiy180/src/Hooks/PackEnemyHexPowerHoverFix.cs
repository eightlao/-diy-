using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using HextechRunesrzdiy180;

namespace HextechRunes;

/// <summary>
/// 外部敌方海克斯的悬浮提示修复（2026-12-19）：官方 MonsterHexCatalog.GetEnemyHexHoverTips 对所有外部条目
/// 自动追加一条 Power 的 FromPower 提示（GetEnemyHexPowerHoverTipTypes 的 external 分支）。我们 13 个敌方效果
/// 的 Power 只是内部记账/占位（并非原版 Strength/Vulnerable 这种可解释的状态），会多出一栏，且之前没有 powers 本地化
/// 而显示 powers.RZDIY_HEX..._ENEMY_POWER.title 的原始键→出错。这里把我们扩展包自己的 Power 从该提示列表里滤掉，
/// 使敌方海克斯和常规只显示主描述，不改变官方源。powers.json 也补齐，避免战斗内能力图标显示原始键。
///
/// 2026-12-21：实机截图仍出现第二栏红框 NOPE（标题/描述=黑蜡烛）。第一层 GetEnemyHexPowerHoverTipTypes 的 postfix
/// 可能因 JIT 内联未生效，因此再在官方 GetEnemyHexHoverTips 返回值上做顶层兜底：扩展包外部敌方 hex 只保留主提示。
/// </summary>
internal static class PackEnemyHexPowerHoverFix
{
	// 注意必须用本文件所在类型取程序集，不能写 typeof(ModEntry)：本文件在 namespace HextechRunes 内，
	// 未限定 ModEntry 会绑定到官方 HextechRunes 的 ModEntry → 把所有官方敌方 hex 当成本扩展包、反向过滤错。
	private static readonly Assembly ExpansionAssembly = typeof(PackEnemyHexPowerHoverFix).Assembly;
	private static MethodInfo? _getIconRelicForMonsterHex;
	private static readonly HashSet<Type> LoggedStrippedTypes = [];

	internal static void Apply(Harmony harmony)
	{
		Assembly baseAsm = typeof(HextechRelicBase).Assembly;
		Type? catalog = baseAsm.GetType("HextechRunes.MonsterHexCatalog");
		MethodInfo? target = catalog?.GetMethod("GetEnemyHexPowerHoverTipTypes", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		MethodInfo? getHoverTips = catalog?.GetMethod("GetEnemyHexHoverTips", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		MethodInfo? getIconRelic = catalog?.GetMethod("GetIconRelicForMonsterHex", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		if (target == null || getHoverTips == null || getIconRelic == null)
		{
			PackLog.Warn("EnemyHover", $"MonsterHexCatalog enemy hover methods not found (types={target != null}, hover={getHoverTips != null}, icon={getIconRelic != null}); extra external power hover not fully filtered.");
			return;
		}

		// 第 1 层：官方 external 分支把注册 PowerType 当作可解释的能力提示返回。我们的敌方 Power 只是内部占位，
		// 因此把本扩展包的 PowerType 列表置空。
		harmony.Patch(target, postfix: new HarmonyMethod(typeof(PackEnemyHexPowerHoverFix).GetMethod(nameof(Postfix), BindingFlags.Static | BindingFlags.NonPublic)!));

		// 第 2 层（2026-12-21）：实际游戏里第 1 层对同程序集小方法可能被 JIT 内联而失效（截图仍多一栏红框 NOPE）。
		// 直接在调用方 MonsterHexCatalog.GetEnemyHexHoverTips 的返回值上按“外部敌方 hex 只保留主提示”再兜底过滤。
		// 本扩展包全部 16 个敌方 hex 的展示遗物都定义在本程序集内（13 个批量 + 3 个外部登记），用反射取图标遗物类型识别。
		_getIconRelicForMonsterHex = getIconRelic;
		harmony.Patch(getHoverTips, postfix: new HarmonyMethod(typeof(PackEnemyHexPowerHoverFix).GetMethod(nameof(GetEnemyHexHoverTipsPostfix), BindingFlags.Static | BindingFlags.NonPublic)!));
		PackLog.Info("EnemyHover", "Installed duplicate enemy-hex hover filters (power types + top-level GetEnemyHexHoverTips).");
	}

	private static void Postfix(ref IReadOnlyList<Type> __result)
	{
		if (__result == null || __result.Count == 0) return;
		foreach (Type powerType in __result)
		{
			if (ReferenceEquals(powerType.Assembly, ExpansionAssembly))
			{
				__result = Array.Empty<Type>();
				return;
			}
		}
	}

	private static void GetEnemyHexHoverTipsPostfix(object[] __args, ref IEnumerable<IHoverTip> __result)
	{
		try
		{
			if (__result == null || __args == null || __args.Length == 0 || _getIconRelicForMonsterHex == null)
			{
				return;
			}

			object? iconRelic = _getIconRelicForMonsterHex.Invoke(null, [__args[0]]);
			if (iconRelic is not RelicModel displayRelic
				|| !ReferenceEquals(displayRelic.GetType().Assembly, ExpansionAssembly))
			{
				return;
			}

			// 扩展包敌方 hex 的其它悬浮条都属于内部占位 Power（上一版过滤未生效时就是这条红色 NOPE）。
			// 原版内置敌方 hex 的形状是“主描述 + 少量可解释能力提示”；扩展包对齐为只保留主描述。
			IHoverTip? mainTip = null;
			int count = 0;
			foreach (IHoverTip tip in __result)
			{
				mainTip ??= tip;
				count++;
			}
			if (count <= 1 || mainTip == null)
			{
				return;
			}

			__result = [mainTip];
			if (LoggedStrippedTypes.Add(displayRelic.GetType()))
			{
				PackLog.Info("EnemyHover", $"Stripped {count - 1} extra hover tip(s) for external enemy hex display relic {displayRelic.GetType().Name} (main description only).");
			}
		}
		catch (Exception ex)
		{
			PackLog.Warn("EnemyHover", $"Top-level enemy-hex hover filter failed: {ex.GetType().Name}: {ex.Message}");
		}
	}
}