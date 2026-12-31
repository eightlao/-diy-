using System.Reflection;
using System.Text.Json;
using HextechRunes;
using MegaCrit.Sts2.Core.Models.Cards;
using HextechRunesrzdiy220;

namespace HextechRunesrzdiy220.Tests;

internal static partial class Program
{
	/// <summary>round246 回归：「升级：完美打击」（RzdiyHex161Rune）拾起时补 3 张完美打击，选牌 footer 同步显示 3 张；
	/// E194 括号内容不进入游戏内描述（H194/11 语 description 保持原文、不出现“3/三”）。</summary>
	private static IEnumerable<string> CheckRound246Rules()
	{
		FieldInfo? copiesField = typeof(RzdiyHex161Rune).GetField("PickupCardCopies", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
		object? copiesValue = copiesField?.GetRawConstantValue();
		if (copiesField == null || !copiesField.IsLiteral || copiesValue is not int copies || copies != 3)
		{
			yield return $"round246: RzdiyHex161Rune.PickupCardCopies must be const 3, got {copiesValue ?? "missing"}";
		}

		MethodInfo? footerOverride = typeof(RzdiyHex161Rune).GetMethod("GetSelectionFooterText", BindingFlags.Instance | BindingFlags.Public);
		if (footerOverride == null || footerOverride.DeclaringType != typeof(RzdiyHex161Rune))
		{
			yield return "round246: RzdiyHex161Rune must override GetSelectionFooterText so the pickup footer shows 3 copies";
		}

		string root = FindPackageDirectory();
		string runeSource = File.ReadAllText(Path.Combine(root, "src", "Runes", "RzdiyHex150_164Runes.cs"));
		int start = runeSource.IndexOf("public sealed class RzdiyHex161Rune", StringComparison.Ordinal);
		int end = runeSource.IndexOf("public sealed class RzdiyHex162Rune", start >= 0 ? start : 0, StringComparison.Ordinal);
		string block = start >= 0 && end > start ? runeSource.Substring(start, end - start) : string.Empty;
		if (block.Length == 0)
		{
			yield return "round246: RzdiyHex161Rune source block not found";
		}
		else
		{
			if (!block.Contains("AddCardCopiesToDeckOrHand<PerfectedStrike>(PickupCardCopies)", StringComparison.Ordinal))
			{
				yield return "round246: RzdiyHex161Rune.AfterObtained must grant PerfectedStrike x3 through AddCardCopiesToDeckOrHand";
			}
			if (block.Contains("base.AfterObtained()", StringComparison.Ordinal))
			{
				yield return "round246: RzdiyHex161Rune must not call base.AfterObtained (that would grant the default 1 extra card)";
			}
			foreach (string marker in new[] { "rzdiyHex161Rune.selectionFooter", "footer.Add(\"CardName\", ModelDb.Card<PerfectedStrike>().Title)", "GetFormattedText()" })
			{
				if (!block.Contains(marker, StringComparison.Ordinal))
				{
					yield return $"round246: RzdiyHex161Rune footer override missing marker {marker}";
				}
			}
		}

		// IL：AfterObtained 的异步状态机必须调用 AddCardCopiesToDeckOrHand<PerfectedStrike>，且不得调用基类 AfterObtained。
		Type? stateMachine = typeof(RzdiyHex161Rune).GetNestedTypes(BindingFlags.NonPublic).FirstOrDefault(static type => type.Name.Contains("AfterObtained", StringComparison.Ordinal));
		MethodInfo? moveNext = stateMachine?.GetMethod("MoveNext", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
		MethodInfo? baseAfterObtained = typeof(CardUpgradeRuneBase<PerfectedStrike>).GetMethod("AfterObtained", BindingFlags.Instance | BindingFlags.Public);
		Type? relicBase = typeof(CardUpgradeRuneBase<PerfectedStrike>).BaseType;
		MethodInfo? openAddCopies = relicBase?.GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).FirstOrDefault(static method => method.Name == "AddCardCopiesToDeckOrHand" && method.IsGenericMethodDefinition && method.GetGenericArguments().Length == 1);
		bool callsAddThree = false;
		bool callsBaseAfterObtained = false;
		byte[]? il = moveNext?.GetMethodBody()?.GetILAsByteArray();
		if (il != null && moveNext != null && openAddCopies != null && baseAfterObtained != null)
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
					if (moveNext.Module.ResolveMethod(token) is not MethodInfo called)
					{
						continue;
					}
					if (called.IsGenericMethod && called.GetGenericMethodDefinition() == openAddCopies && called.GetGenericArguments().Length == 1 && called.GetGenericArguments()[0] == typeof(PerfectedStrike))
					{
						callsAddThree = true;
					}
					if (called.Module == baseAfterObtained.Module && called.MetadataToken == baseAfterObtained.MetadataToken)
					{
						callsBaseAfterObtained = true;
					}
				}
				catch (ArgumentException)
				{
				}
			}
		}
		if (!callsAddThree || callsBaseAfterObtained)
		{
			yield return $"round246: AfterObtained IL must call AddCardCopiesToDeckOrHand<PerfectedStrike> and not base.AfterObtained (callsAdd={callsAddThree}, callsBase={callsBaseAfterObtained})";
		}

		// 11 语：新增 footer 必须含 3 与 {CardName}；RZDIY_HEX161_RUNE.description 不得泄漏“3/三/three”。
		string[] languages = ["ara", "eng", "esp", "fra", "jpn", "kor", "ptb", "rus", "spa", "tha", "zhs"];
		foreach (string lang in languages)
		{
			string path = Path.Combine(root, "assets", "localization", lang, "relics.json");
			string? footer = null;
			string? description = null;
			string? parseError = null;
			try
			{
				using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
				if (document.RootElement.TryGetProperty("rzdiyHex161Rune.selectionFooter", out JsonElement footerValue) && footerValue.ValueKind == JsonValueKind.String)
				{
					footer = footerValue.GetString();
				}
				if (document.RootElement.TryGetProperty("RZDIY_HEX161_RUNE.description", out JsonElement descriptionValue) && descriptionValue.ValueKind == JsonValueKind.String)
				{
					description = descriptionValue.GetString();
				}
			}
			catch (JsonException ex)
			{
				parseError = ex.Message;
			}
			if (parseError != null)
			{
				yield return $"round246: {lang}/relics.json is invalid JSON: {parseError}";
				continue;
			}
			if (footer == null || !footer.Contains("3", StringComparison.Ordinal) || !footer.Contains("{CardName}", StringComparison.Ordinal))
			{
				yield return $"round246: {lang} rzdiyHex161Rune.selectionFooter must contain 3 and {{CardName}}, got {footer ?? "missing"}";
			}
			if (description == null)
			{
				yield return $"round246: {lang} RZDIY_HEX161_RUNE.description missing";
			}
			else if (description.Contains("三", StringComparison.Ordinal) || description.Contains("3", StringComparison.Ordinal) || description.Contains("three", StringComparison.OrdinalIgnoreCase))
			{
				yield return $"round246: {lang} RZDIY_HEX161_RUNE.description must not display the hidden pickup count, got {description}";
			}
		}
		string zhsPath = Path.Combine(root, "assets", "localization", "zhs", "relics.json");
		using (JsonDocument zhsDoc = JsonDocument.Parse(File.ReadAllText(zhsPath)))
		{
			string zhsDescription = zhsDoc.RootElement.GetProperty("RZDIY_HEX161_RUNE.description").GetString() ?? string.Empty;
			if (zhsDescription != "你的[gold]完美打击[/gold]将你的所有牌判定为[gold]打击[/gold]。")
			{
				yield return $"round246: zhs RZDIY_HEX161_RUNE.description changed unexpectedly, got {zhsDescription}";
			}
			string zhsFooter = zhsDoc.RootElement.GetProperty("rzdiyHex161Rune.selectionFooter").GetString() ?? string.Empty;
			if (!zhsFooter.Contains("3张", StringComparison.Ordinal) || !zhsFooter.Contains("[gold]{CardName}[/gold]", StringComparison.Ordinal))
			{
				yield return $"round246: zhs selectionFooter should show 3 copies of the card, got {zhsFooter}";
			}
		}
	}
}
