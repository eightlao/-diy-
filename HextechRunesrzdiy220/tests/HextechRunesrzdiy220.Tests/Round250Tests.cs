using System.Text.Json;
using HextechRunes;
using HextechRunesrzdiy220;
using MegaCrit.Sts2.Core.Entities.Cards;

namespace HextechRunesrzdiy220.Tests;

internal static partial class Program
{
	/// <summary>round250 回归：创造与匕首（068）新体系权重、特殊金色刷新、尘封魔典排除、药水替换与文本同步。</summary>
	private static IEnumerable<string> CheckRound250Rules()
	{
		List<string> errors = [];
		void Check(bool ok, string label)
		{
			if (!ok)
			{
				errors.Add("round250: " + label);
			}
		}

		// 1) 特殊金色刷新概率：S = min(2G, 100-G)，普通 G 保持，二者互斥且合计不超过 100%。
		Check(RzdiyHex068Rules.GetSpecialGoldenChancePercent(0) == 0, "G=0 => S=0");
		Check(RzdiyHex068Rules.GetSpecialGoldenChancePercent(5) == 10, "G=5 => S=10");
		Check(RzdiyHex068Rules.GetSpecialGoldenChancePercent(10) == 20, "G=10 => S=20");
		Check(RzdiyHex068Rules.GetSpecialGoldenChancePercent(33) == 66, "G=33 => S=66");
		Check(RzdiyHex068Rules.GetSpecialGoldenChancePercent(34) == 66, "G=34 => S=66 (cap 100-G)");
		Check(RzdiyHex068Rules.GetSpecialGoldenChancePercent(50) == 50, "G=50 => S=50");
		Check(RzdiyHex068Rules.GetSpecialGoldenChancePercent(60) == 40, "G=60 => S=40");
		Check(RzdiyHex068Rules.GetSpecialGoldenChancePercent(75) == 25, "G=75 => S=25");
		Check(RzdiyHex068Rules.GetSpecialGoldenChancePercent(99) == 1, "G=99 => S=1");
		Check(RzdiyHex068Rules.GetSpecialGoldenChancePercent(100) == 0, "G=100 => S=0");
		Check(RzdiyHex068Rules.GetSpecialGoldenChancePercent(-5) == 0, "G<0 clamps to 0");
		Check(RzdiyHex068Rules.GetSpecialGoldenChancePercent(150) == 0, "G>100 clamps to 100");
		for (int g = 0; g <= 100; g++)
		{
			int s = RzdiyHex068Rules.GetSpecialGoldenChancePercent(g);
			int d = RzdiyHex068Rules.GetSpecialGoldenRollDenominator(g);
			Check(s >= 0 && s <= 100 - g, $"G={g}: S={s} must fit within 100-G");
			Check(g + s <= 100, $"G={g}: G+S must be <= 100");
			if (d > 0)
			{
				// 普通判定 0..99 有 G 个命中；仅普通未命中时以 0..d-1 判特殊，前 S 个命中。
				long totalOutcomes = 100L * d;
				long normalOutcomes = g * d;
				long specialOutcomes = d * s;
				Check(normalOutcomes + specialOutcomes <= totalOutcomes, $"G={g}: outcome partition fits");
				Check(normalOutcomes == totalOutcomes * g / 100, $"G={g}: normal stays at G%");
				Check(specialOutcomes == totalOutcomes * s / 100, $"G={g}: special unconditional probability is S%");
				Check(RzdiyHex068Rules.ShouldActivateSpecialGoldenReroll(g, -1) == false, $"G={g}: negative roll rejected");
				Check(RzdiyHex068Rules.ShouldActivateSpecialGoldenReroll(g, s) == false, $"G={g}: roll==S is miss");
				if (s > 0)
				{
					Check(RzdiyHex068Rules.ShouldActivateSpecialGoldenReroll(g, 0) && RzdiyHex068Rules.ShouldActivateSpecialGoldenReroll(g, s - 1), $"G={g}: rolls [0,S) hit");
				}
			}
		}
		Check(RzdiyHex068Rules.ShouldActivateSpecialGoldenReroll(100, 0) == false, "G=100 has no special branch");
		Check(RzdiyHex068Rules.IsSpecialGoldenRerollEligibleRarity(HextechRarityTier.Silver), "Silver is non-prismatic eligible");
		Check(RzdiyHex068Rules.IsSpecialGoldenRerollEligibleRarity(HextechRarityTier.Gold), "Gold is non-prismatic eligible");
		Check(!RzdiyHex068Rules.IsSpecialGoldenRerollEligibleRarity(HextechRarityTier.Prismatic), "Prismatic is not eligible");

		// 2) 新体系集合与权重倍率。
		Check(RzdiyHex068Rules.Poison.Cards.Count == 13 && RzdiyHex068Rules.Starlight.Cards.Count == 36, "removed card counts (Poison 13, Starlight 36)");
		Check(RzdiyHex068Rules.Colorless.Cards.Count == 6 && RzdiyHex068Rules.Shiv.Cards.Count == 13, "gained card counts (Colorless 6, Shiv 13)");
		Check(RzdiyHex068Rules.Poison.Relics.Count == 4 && RzdiyHex068Rules.Starlight.Relics.Count == 6, "removed relic counts (Poison 4, Starlight 6)");
		Check(RzdiyHex068Rules.Colorless.Relics.Count == 0 && RzdiyHex068Rules.Shiv.Relics.Count == 0, "new systems have no exclusive normal relics");
		Check(RzdiyHex068Rules.Colorless.Potions.Count == 1 && RzdiyHex068Rules.Colorless.Potions.Contains(typeof(MegaCrit.Sts2.Core.Models.Potions.CosmicConcoction)), "Colorless potion = CosmicConcoction");
		Check(RzdiyHex068Rules.Shiv.Potions.Count == 1 && RzdiyHex068Rules.Shiv.Potions.Contains(typeof(MegaCrit.Sts2.Core.Models.Potions.CunningPotion)), "Shiv potion = CunningPotion");
		Check(RzdiyHex068Rules.Poison.Potions.Contains(typeof(MegaCrit.Sts2.Core.Models.Potions.PoisonPotion)), "Poison potion = PoisonPotion");
		Check(RzdiyHex068Rules.Starlight.Potions.Contains(typeof(MegaCrit.Sts2.Core.Models.Potions.StarPotion)), "Starlight potion = StarPotion");
		Check(RzdiyHex068Rules.Poison.HexTagKey == "POISON" && RzdiyHex068Rules.Starlight.HexTagKey == "STARLIGHT", "removed hex tag keys");
		Check(RzdiyHex068Rules.Colorless.HexTagKey == "COLORLESS" && RzdiyHex068Rules.Shiv.HexTagKey == "SHIV", "gained hex tag keys");
		Check(RzdiyHex068Rules.GetCardWeightMultiplier(true, true, CardRarity.Uncommon) == 2, "gained Uncommon card x2");
		Check(RzdiyHex068Rules.GetCardWeightMultiplier(true, true, CardRarity.Rare) == 2, "gained Rare card x2");
		Check(RzdiyHex068Rules.GetCardWeightMultiplier(true, true, CardRarity.Common) == 1, "gained Common card x1");
		Check(RzdiyHex068Rules.GetCardWeightMultiplier(true, false, CardRarity.Rare) == 1, "non-gained Rare card x1");
		Check(RzdiyHex068Rules.GetCardWeightMultiplier(false, true, CardRarity.Rare) == 1, "inactive 068 does not boost cards");
		Check(RzdiyHex068Rules.GetRuneWeightMultiplier(true, true) == 2 && RzdiyHex068Rules.GetRuneWeightMultiplier(true, false) == 1, "gained hextech rune x2 only");
		Check(RzdiyHex068Rules.GetRuneWeightMultiplier(false, true) == 1, "inactive 068 does not boost runes");
		Check(RzdiyHex068Rules.SelectWeightedIndex([1, 2, 1], 0) == 0 && RzdiyHex068Rules.SelectWeightedIndex([1, 2, 1], 1) == 1 && RzdiyHex068Rules.SelectWeightedIndex([1, 2, 1], 2) == 1 && RzdiyHex068Rules.SelectWeightedIndex([1, 2, 1], 3) == 2, "weighted index table");
		Check(RzdiyHex068Rules.BlocksDustyTome(false, false) == false && RzdiyHex068Rules.BlocksDustyTome(true, false) == false && RzdiyHex068Rules.BlocksDustyTome(false, true) == false, "DustyTome block only for Regent with 068");
		Check(RzdiyHex068Rules.BlocksDustyTome(true, true), "Regent with 068 blocks DustyTome");

		// 3) 源码接线与补丁目标。
		string root = FindPackageDirectory();
		string Read(string relative) => File.ReadAllText(Path.Combine(root, relative));
		string rune = Read(Path.Combine("src", "Runes", "RzdiyHex068Rune.cs"));
		Check(rune.Contains("RzdiyHex068Rules.GetExchange", StringComparison.Ordinal), "068 rune uses shared rules");
		Check(rune.Contains("PotionCmd.Discard(potion)", StringComparison.Ordinal), "068 removes held old-system potions on obtain");
		Check(rune.Contains("Owner.Potions.Where(removed.Includes)", StringComparison.Ordinal), "068 scans held potions");
		string weightSource = Read(Path.Combine("src", "Runes", "RzdiyHex068RuneWeightPatches.cs"));
		foreach (string marker in new[] { "BuildSelectionWeightsMethod", "RerollSingleOptionMethod", "BuildSelectableRunesForRarityMethod", "BuildStableSelectableRunesForRarityMethod", "ApplyGainedMultiplier", "RzdiyHex068Rules.GetRuneWeightMultiplier", "RzdiyHex068RuneWeightContext" })
		{
			Check(weightSource.Contains(marker, StringComparison.Ordinal), $"rune weight source missing {marker}");
		}
		string cardSource = Read(Path.Combine("src", "Runes", "RzdiyHex068CardWeightPatches.cs"));
		foreach (string marker in new[] { "PickWeightedCard", "CreateForReward", "CreateForMerchant", "RzdiyHex068Rules.GetCardWeightMultiplier", "RollForRarity", "RollForUpgrade" })
		{
			Check(cardSource.Contains(marker, StringComparison.Ordinal), $"card weight source missing {marker}");
		}
		string potionSource = Read(Path.Combine("src", "Runes", "RzdiyHex068PotionPatches.cs"));
		foreach (string marker in new[] { "CosmicConcoction", "CunningPotion", "GetPotionOptions", "CreateRandomPotionsOutOfCombat", "CreateRandomPotionInCombat", "PotionReward", "SilentPotionPool", "RegentPotionPool", "FindPlayerByUnlockState", "AdjustCharacterPool", "IsGainedPotion(player, potion) ? 2 : 1", "0.1f", "0.35f" })
		{
			Check(potionSource.Contains(marker, StringComparison.Ordinal), $"potion source missing {marker}");
		}
		string goldenSource = Read(Path.Combine("src", "Runes", "RzdiyHex068GoldenRerollPatches.cs"));
		foreach (string marker in new[] { "SessionCreateMethod", "SessionConstructor", "GetGoldenRerollOverrideMethod", "BuildRerollCandidatesMethod", "rdiy-068-special-golden-reroll", "GetSpecialGoldenChancePercent", "GetSpecialGoldenRollDenominator", "exchange.Gained.Includes(relic)", "SpecialSessions", "SetCurrentRerollSession" })
		{
			Check(goldenSource.Contains(marker, StringComparison.Ordinal), $"special golden source missing {marker}");
		}
		Check(!goldenSource.Contains("ShouldActivate(", StringComparison.Ordinal), "special golden must not replace vanilla normal golden roll");
		string tomeSource = Read(Path.Combine("src", "Runes", "RzdiyHex068DustyTomePatches.cs"));
		foreach (string marker in new[] { "GenerateInitialOptions", "SetupForPlayer", "DustyTome", "BlocksDustyTome", "option.Relic is not DustyTome" })
		{
			Check(tomeSource.Contains(marker, StringComparison.Ordinal), $"DustyTome source missing {marker}");
		}
		string ancientSource = Read(Path.Combine("src", "Shared", "AncientRelicSetup.cs"));
		Check(ancientSource.Contains("RzdiyHex068Rules.BlocksDustyTome(player)", StringComparison.Ordinal), "AncientRelicSetup excludes DustyTome for Regent with 068 (025/062/063/150)");
		Check(HextechInternals.BuildSelectionWeightsMethod != null && HextechInternals.BuildSelectableRunesForRarityMethod != null && HextechInternals.BuildStableSelectableRunesForRarityMethod != null, "rune weight patch targets bound");
		Check(HextechInternals.RerollSingleOptionMethod != null && HextechInternals.BuildRerollCandidatesMethod != null && HextechInternals.BuildRuneTagWeights != null && HextechInternals.IsRuneForCharacter != null, "reroll/weight helper bindings present");
		Check(RzdiyHex068SpecialGolden.SessionCreateMethod != null && RzdiyHex068SpecialGolden.SessionConstructor != null && RzdiyHex068SpecialGolden.GetGoldenRerollOverrideMethod != null && RzdiyHex068SpecialGolden.IsActiveSetter != null, "golden reroll reflection bindings present");
		Check(RzdiyHex068CardWeights.RollForRarityMethod != null && RzdiyHex068CardWeights.GetNextAllowedRarityMethod != null && RzdiyHex068CardWeights.RollForUpgradeMethod != null, "CardFactory reflection bindings present");
		Check(RzdiyHex068PotionRules.PotionRewardSetterAvailable, "PotionReward.Potion setter binding present");
		string rule029Source = Read(Path.Combine("src", "Runes", "RzdiyHex029Rune.cs"));
		Check(rule029Source.Contains("RzdiyHex068Rules.TryGetExchange(owner)", StringComparison.Ordinal) && rule029Source.Contains("removed?.Contains(card.GetType()) != true", StringComparison.Ordinal), "029 ancient generation respects 068 removed archetype");

		// 4) 11 语 068 描述：追加高稀有度新体系一行。
		string[] languages = ["ara", "eng", "esp", "fra", "jpn", "kor", "ptb", "rus", "spa", "tha", "zhs"];
		Dictionary<string, string> appended = new()
		{
			["zhs"] = "新体系的高稀有度物品会更容易出现。",
			["eng"] = "High-rarity items of the new archetypes are more likely to appear.",
			["ara"] = "من الأرجح أن تظهر عناصر النمط الجديد عالية الندرة أكثر.",
			["esp"] = "Es más probable que aparezcan objetos de alta rareza del nuevo arquetipo.",
			["fra"] = "Les objets de haute rareté du nouvel archétype ont plus de chances d’apparaître.",
			["jpn"] = "新体系のレア度の高いアイテムが出現しやすくなる。",
			["kor"] = "새로운 계열의 높은 희귀도 아이템이 더 자주 등장합니다.",
			["ptb"] = "Itens de alta raridade do novo arquétipo aparecem com mais frequência.",
			["rus"] = "Предметы высокой редкости нового архетипа встречаются чаще.",
			["spa"] = "Es más probable que aparezcan objetos de alta rareza del nuevo arquetipo.",
			["tha"] = "ไอเทมระดับสูงของสายใหม่มีโอกาสปรากฏมากขึ้น",
		};
		foreach (string language in languages)
		{
			string path = Path.Combine(root, "assets", "localization", language, "relics.json");
			string? description = null;
			string? parseError = null;
			try
			{
				using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
				if (document.RootElement.TryGetProperty("RZDIY_HEX068_RUNE.description", out JsonElement value) && value.ValueKind == JsonValueKind.String)
				{
					description = value.GetString();
				}
			}
			catch (JsonException ex)
			{
				parseError = ex.Message;
			}
			if (parseError != null)
			{
				errors.Add($"round250: {language}/relics.json invalid JSON: {parseError}");
				continue;
			}
			if (description == null)
			{
				errors.Add($"round250: {language} 068 description missing");
				continue;
			}
			string[] descriptionLines = description.Split('\n');
			Check(descriptionLines.Length == 3, $"{language} 068 description must have 3 lines");
			Check(description.EndsWith("\n" + appended[language], StringComparison.Ordinal), $"{language} 068 appended line mismatch");
			if (language == "zhs")
			{
				string expected = "如果你是猎人：你不再获得中毒流派的卡牌和海克斯，改为可以获得储君的无色流派卡牌和海克斯。\n如果你是储君：你不再获得[gold]辉星[/gold]流派的卡牌和海克斯，改为可以获得猎人的[gold]小刀[/gold]流派卡牌和海克斯。\n" + appended["zhs"];
				Check(description == expected, "zhs 068 description full text");
			}
			if (language == "eng")
			{
				string expected = "As the Silent: you no longer find Poison cards and runes. You can find the Regent's Colorless cards and runes instead.\nAs the Regent: you no longer find [gold]Star[/gold] cards and runes. You can find the Silent's [gold]Shiv[/gold] cards and runes instead.\n" + appended["eng"];
				Check(description == expected, "eng 068 description full text");
			}
		}

		foreach (string error in errors)
		{
			yield return error;
		}
	}
}
