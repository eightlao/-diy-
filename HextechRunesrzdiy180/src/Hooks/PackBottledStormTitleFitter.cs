using System.Reflection;
using Godot;
using HarmonyLib;
using HextechRunesrzdiy180;
using MegaCrit.Sts2.addons.mega_text;

namespace HextechRunes;

/// <summary>
/// 「瓶装旋风与火焰与闪电」标题过长，官方 UI 中会截断掉最后 1 个字。
/// 只对这一个海克斯做字体缩小（其它海克斯字号不变）：
/// ① 三选一/展示卡标题（HextechRuneSelectionScreen.CreateCardButton）：MaxFontSize 28→24；
/// ② 配置菜单「海克斯池」格子名称（HextechRuneConfigMenuHooks.CreateRuneNameLabel）：13→12。
/// 官方程序集不改，经 Harmony postfix 在标签创建后调整字号。
/// </summary>
internal static class PackBottledStormTitleFitter
{
	private const string LongTitle = "瓶装旋风与火焰与闪电";
	private const int CardTitleMaxFontSize = 24;
	private const int ConfigTitleFontSize = 12;

	internal static void Apply(Harmony harmony)
	{
		Assembly baseAsm = typeof(HextechRelicBase).Assembly;
		Type? screenType = baseAsm.GetType("HextechRunes.HextechRuneSelectionScreen");
		MethodInfo? createCardButton = screenType?.GetMethod(
			"CreateCardButton",
			BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
			binder: null,
			types: [typeof(RelicModel), typeof(int)],
			modifiers: null);
		if (createCardButton == null)
		{
			PackLog.Warn("TitleFit", "CreateCardButton not found; option-card title shrink not applied.");
		}
		else
		{
			harmony.Patch(createCardButton, postfix: new HarmonyMethod(typeof(PackBottledStormTitleFitter).GetMethod(nameof(AfterCreateCardButton), BindingFlags.Static | BindingFlags.NonPublic)!));
		}

		Type? configHooksType = baseAsm.GetType("HextechRunes.HextechRuneConfigMenuHooks");
		MethodInfo? createRuneNameLabel = configHooksType?.GetMethod(
			"CreateRuneNameLabel",
			BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
			binder: null,
			types: [typeof(string)],
			modifiers: null);
		if (createRuneNameLabel == null)
		{
			PackLog.Warn("TitleFit", "CreateRuneNameLabel not found; config-grid title shrink not applied.");
		}
		else
		{
			harmony.Patch(createRuneNameLabel, postfix: new HarmonyMethod(typeof(PackBottledStormTitleFitter).GetMethod(nameof(AfterCreateRuneNameLabel), BindingFlags.Static | BindingFlags.NonPublic)!));
		}

		PackLog.Info("TitleFit", "Installed per-rune title font shrink for 瓶装旋风与火焰与闪电.");
	}

	private static void AfterCreateCardButton(RelicModel relic, Button __result)
	{
		if (relic is not BottledStormRune || __result == null) return;
		string titleText = relic.Title.GetFormattedText();
		MegaLabel? title = FindMegaLabel(__result, titleText);
		if (title == null) return;
		title.MaxFontSize = CardTitleMaxFontSize;
		title.MinFontSize = 16;
		title.AddThemeFontSizeOverride("font_size", CardTitleMaxFontSize);
	}

	private static MegaLabel? FindMegaLabel(Node node, string text)
	{
		foreach (Node child in node.GetChildren())
		{
			if (child is MegaLabel label && label.Text == text) return label;
			MegaLabel? nested = FindMegaLabel(child, text);
			if (nested != null) return nested;
		}
		return null;
	}

	private static void AfterCreateRuneNameLabel(string text, Label __result)
	{
		if (__result == null || text != LongTitle) return;
		__result.AddThemeFontSizeOverride("font_size", ConfigTitleFontSize);
	}
}
