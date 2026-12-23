using System.Reflection;
using HarmonyLib;
using HextechRunesrzdiy180;

namespace HextechRunes;

/// <summary>
/// 联机专属海克斯（感染棱柱 / 同协共振 / 神圣共鸣 / 永恒回响）的可见性硬规则：
/// 1) 选池与发放仍由各自的 IsAvailableForPlayer => IsNetworkMultiplayer() 拦下；
/// 2) 配置菜单「海克斯池」、图鉴/检视列表原本只看 IsPlayerRuneTypeShownInUi，不看联机状态，
///    在单机仍会列出——这里给官方 HextechCatalog.IsPlayerRuneTypeShownInUi 挂 postfix，
///    非联机时把四枚联机专属符文从 UI 隐藏（进入联机对局后仍正常显示）。
/// 官方程序集保持原样，不改 base 源码。
/// </summary>
internal static class PackMultiplayerOnlyVisibility
{
	private static readonly HashSet<Type> MultiplayerOnlyRuneTypes =
	[
		typeof(InfectedPrismRune), typeof(HarmonicResonanceRune), typeof(DivineResonanceRune), typeof(EternalEchoRune)
	];

	internal static bool IsMultiplayerOnlyType(Type runeType) => MultiplayerOnlyRuneTypes.Contains(runeType);

	internal static void Patch(Harmony harmony)
	{
		Type? catalogType = typeof(HextechRelicBase).Assembly.GetType("HextechRunes.HextechCatalog");
		MethodInfo? target = catalogType?.GetMethod(
			"IsPlayerRuneTypeShownInUi",
			BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static,
			binder: null,
			types: [typeof(Type)],
			modifiers: null);
		if (target == null)
		{
			PackLog.Warn("Visibility", "HextechCatalog.IsPlayerRuneTypeShownInUi not found; multiplayer-only UI filter not applied.");
			return;
		}

		MethodInfo postfix = typeof(PackMultiplayerOnlyVisibility).GetMethod(nameof(Postfix), BindingFlags.Static | BindingFlags.NonPublic)!;
		harmony.Patch(target, postfix: new HarmonyMethod(postfix));
		PackLog.Info("Visibility", "Installed multiplayer-only UI visibility filter (4 runes hidden outside co-op).");
	}

	private static void Postfix(Type runeType, ref bool __result)
	{
		if (__result && MultiplayerOnlyRuneTypes.Contains(runeType) && !HextechRelicBase.IsNetworkMultiplayerRun())
		{
			__result = false;
		}
	}
}
