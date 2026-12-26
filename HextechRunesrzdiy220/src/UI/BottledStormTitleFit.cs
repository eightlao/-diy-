using Godot;
using MegaCrit.Sts2.addons.mega_text;

namespace HextechRunesrzdiy220;

/// <summary>「瓶装旋风与火焰与闪电」的标题比其他海克斯长，按本体的默认字号会被截掉末尾，只对它缩小字号。</summary>
internal static class BottledStormTitleFit
{
	private const int CardMaxFontSize = 24;
	private const int CardMinFontSize = 16;
	private const int ConfigFontSize = 12;

	private static string Title => ModelDb.Relic<BottledStormRune>().Title.GetFormattedText();

	/// <summary>选择界面的卡片标题。</summary>
	[HarmonyPatch]
	[PackPatch("ui.bottled-storm.card-title", "瓶装旋风与火焰与闪电的标题显示", Hexes = [typeof(BottledStormRune)], Optional = true)]
	private static class CardTitlePatch
	{
		[HarmonyTargetMethod]
		private static MethodBase? TargetMethod() => HextechInternals.CreateCardButton;

		[HarmonyPostfix]
		private static void Postfix(RelicModel relic, Button __result)
		{
			if (relic is BottledStormRune && FindLabel(__result, relic.Title.GetFormattedText()) is { } label)
			{
				label.MaxFontSize = CardMaxFontSize;
				label.MinFontSize = CardMinFontSize;
				label.AddThemeFontSizeOverride("font_size", CardMaxFontSize);
			}
		}

		private static MegaLabel? FindLabel(Node node, string text)
		{
			foreach (Node child in node.GetChildren())
			{
				if (child is MegaLabel label && label.Text == text)
				{
					return label;
				}

				if (FindLabel(child, text) is { } nested)
				{
					return nested;
				}
			}

			return null;
		}
	}

	/// <summary>配置菜单里的海克斯名称。</summary>
	[HarmonyPatch]
	[PackPatch("ui.bottled-storm.config-title", "瓶装旋风与火焰与闪电的标题显示", Hexes = [typeof(BottledStormRune)], Optional = true)]
	private static class ConfigTitlePatch
	{
		[HarmonyTargetMethod]
		private static MethodBase? TargetMethod() => HextechInternals.CreateConfigRuneNameLabel;

		[HarmonyPostfix]
		private static void Postfix(string text, Label __result)
		{
			if (text == Title)
			{
				__result.AddThemeFontSizeOverride("font_size", ConfigFontSize);
			}
		}
	}
}
