using System.Reflection;
using System.Text.Json;
using HextechRunes;
using MegaCrit.Sts2.Core.Models;

namespace HextechRunesrzdiy220.Tests;

internal static partial class Program
{
	/// <summary>
	/// round256 回归：敌方「超前消费」同步为每幕前 3/4/5 个属性锻造器价格翻倍；
	/// 敌方「蛇吞象」实际结算与 11 语描述同步为最大生命值 5%；
	/// 「冥想」注册为默认禁用（可在配置菜单手动开启），已有配置一次性迁移加入禁用集。
	/// </summary>
	private static IEnumerable<string> CheckRound256Rules()
	{
		List<string> errors = [];
		void Check(bool ok, string label, string detail = "")
		{
			if (!ok)
			{
				errors.Add("round256: " + label + (detail.Length > 0 ? " :: " + detail : ""));
			}
		}

		EnsureTestModelDb();
		string root = FindPackageDirectory();
		string Read(string relative) => File.ReadAllText(Path.Combine(root, relative));
		string source044 = Read(Path.Combine("src", "EnemyHexes", "RzdiyHex044EnemyHex.cs"));
		string source165 = Read(Path.Combine("src", "EnemyHexes", "RzdiyHex165_186EnemyHexes.cs"));
		string playerCatalog = Read(Path.Combine("src", "Content", "PackCatalog.PlayerHexes.cs"));
		string modEntry = Read(Path.Combine("src", "ModEntry.cs"));
		string migration = Read(Path.Combine("src", "Upstream", "HextechMeditationDefaultDisable.cs"));

		// 1) 敌方超前消费：实际阈值、注册档位与 11 语文案统一为 3/4/5。
		Check(RzdiyHex044EnemyPower.ForgesDoubledAct1 == 3 && RzdiyHex044EnemyPower.ForgesDoubledAct2 == 4 && RzdiyHex044EnemyPower.ForgesDoubledAct3 == 5, "044 tier constants are 3/4/5");
		Check(source044.Contains("EnemyHexRules.TierValue(runState, ForgesDoubledAct1, ForgesDoubledAct2, ForgesDoubledAct3)", StringComparison.Ordinal), "044 price patch uses 3/4/5 tier constants");
		Check(!source044.Contains("TierValue(runState, 2, 3, 4)", StringComparison.Ordinal), "044 no longer uses old 2/3/4 thresholds");
		EnemyHexEntry[] enemies = (EnemyHexEntry[]?)typeof(PackCatalog).GetField("EnemyHexes", BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null) ?? [];
		EnemyHexEntry? overSpend = enemies.FirstOrDefault(static entry => entry.Power == typeof(RzdiyHex044EnemyPower));
		Check(overSpend is not null, "044 enemy hex entry is registered");
		if (overSpend is { } entry044)
		{
			Check(entry044.DisplayRelic == typeof(RzdiyHex043Rune) && entry044.Rarity == HextechRarityTier.Prismatic, "044 keeps display relic 043 and Prismatic tier");
			Check(entry044.AmountAct1 == 3 && entry044.AmountAct2 == 4 && entry044.AmountAct3 == 5, "044 registered tiers are 3/4/5", $"{entry044.AmountAct1}/{entry044.AmountAct2}/{entry044.AmountAct3}");
		}

		// 2) 敌方蛇吞象：实际按最大生命值 5% 向下取整（至少 1 层）。
		Check(RzdiyHex165EnemyPower.PoisonMaxHpPercent == 5m, "165 PoisonMaxHpPercent is 5");
		Check(source165.Contains("PoisonMaxHpPercent = 5m", StringComparison.Ordinal) && source165.Contains("Math.Floor(maxHp * PoisonMaxHpPercent / 100m)", StringComparison.Ordinal), "165 computes floor(maxHp * 5%)");
		(int MaxHp, int Expected)[] poisonCases = [(0, 1), (1, 1), (19, 1), (20, 1), (21, 1), (39, 1), (40, 2), (99, 4), (100, 5), (101, 5), (199, 9), (250, 12)];
		foreach ((int maxHp, int expected) in poisonCases)
		{
			int actual = RzdiyHex165EnemyPower.PoisonStacksFor(maxHp);
			Check(actual == expected, $"165 PoisonStacksFor({maxHp}) expected {expected}, got {actual}");
		}

		// 3) 11 语：044 enemyDescription 用 3/4/5；165 的两条描述都用 5%。玩家 043 的 5 次上限不受影响。
		string[] languages = ["ara", "eng", "esp", "fra", "jpn", "kor", "ptb", "rus", "spa", "tha", "zhs"];
		foreach (string language in languages)
		{
			string path = Path.Combine(root, "assets", "localization", language, "relics.json");
			using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
			string overSpendText = document.RootElement.GetProperty("rzdiyHex043Rune.enemyDescription").GetString() ?? "";
			string snakeDescription = document.RootElement.GetProperty("RZDIY_HEX165_ENEMY_RUNE.description").GetString() ?? "";
			string snakeEnemyDescription = document.RootElement.GetProperty("rzdiyHex165EnemyRune.enemyDescription").GetString() ?? "";
			string player043 = document.RootElement.GetProperty("RZDIY_HEX043_RUNE.description").GetString() ?? "";
			Check(overSpendText.Contains("[blue]3[/blue]/[blue]4[/blue]/[blue]5[/blue]", StringComparison.Ordinal) && !overSpendText.Contains("[blue]2[/blue]", StringComparison.Ordinal), $"044 localization {language} says 3/4/5", overSpendText);
			Check(snakeDescription.Contains("[blue]5%[/blue]", StringComparison.Ordinal) && !snakeDescription.Contains("[blue]4%[/blue]", StringComparison.Ordinal), $"165 description {language} says 5%", snakeDescription);
			Check(snakeEnemyDescription.Contains("[blue]5%[/blue]", StringComparison.Ordinal) && !snakeEnemyDescription.Contains("[blue]4%[/blue]", StringComparison.Ordinal), $"165 enemyDescription {language} says 5%", snakeEnemyDescription);
			Check(player043.Contains("[blue]5[/blue]", StringComparison.Ordinal), $"043 player localization {language} still allows 5 purchases", player043);
		}

		// 4) 冥想默认禁用：新配置由 Disabled flag 生效，已有配置由一次性迁移写入 disabled_player_rune_ids。
		PlayerRuneRegistration? meditation = HextechInternals.GetPlayerRuneRegistrations()
			.Where(static registration => registration.Type == typeof(RzdiyHex147Rune))
			.Cast<PlayerRuneRegistration?>()
			.FirstOrDefault();
		Check(meditation is not null, "147 is registered");
		if (meditation is { } registration147)
		{
			Check(registration147.Flags.HasFlag(PlayerRuneFlags.Disabled), "147 registration carries PlayerRuneFlags.Disabled");
			Check((registration147.Flags & (PlayerRuneFlags.SelectionExcluded | PlayerRuneFlags.Hidden)) == 0, "147 remains configurable (not selected-excluded or hidden)");
			Check(registration147.Rarity == HextechRarityTier.Gold && registration147.CharacterPool == null, "147 keeps Gold universal identity");
		}
		bool configurable = HextechInternals.Registration?.GetAllConfigurableRuneTypes().Contains(typeof(RzdiyHex147Rune)) == true;
		Check(configurable, "147 remains in the configurable rune list for manual enabling");
		Type? configType = typeof(HextechRunesApi).Assembly.GetType("HextechRunes.HextechRuneConfiguration");
		MethodInfo? getDefaultDisabled = configType?.GetMethod("GetDefaultDisabledPlayerRuneIds", BindingFlags.Public | BindingFlags.Static);
		System.Collections.IEnumerable? defaults = getDefaultDisabled?.Invoke(null, null) as System.Collections.IEnumerable;
		bool defaultDisabled = defaults != null && defaults.Cast<object>().Any(static id => string.Equals(id.ToString(), HextechMeditationDefaultDisable.ConfigId, StringComparison.Ordinal));
		Check(defaultDisabled, "147 is in the base mod default disabled player rune ids");
		Check(HextechMeditationDefaultDisable.ConfigId == ModelDb.GetId<RzdiyHex147Rune>().Entry, "147 migration config id matches model id", HextechMeditationDefaultDisable.ConfigId);
		Check(HextechMeditationDefaultDisable.MarkerFileName == "rzdiy_meditation_default_disabled_v1.marker", "147 migration marker is versioned");
		HashSet<string> disabled = new(StringComparer.Ordinal);
		Check(HextechMeditationDefaultDisable.AddToDisabledPlayerRuneIds(disabled) && disabled.Contains(HextechMeditationDefaultDisable.ConfigId), "147 migration adds the config id");
		Check(!HextechMeditationDefaultDisable.AddToDisabledPlayerRuneIds(disabled), "147 migration add is idempotent");
		Check(playerCatalog.Contains("Hex<RzdiyHex147Rune>(Gold, flags: PlayerRuneFlags.Disabled)", StringComparison.Ordinal), "PackCatalog registers 147 with Disabled flag");
		Check(modEntry.Contains("HextechGambitDefaultDisable.ApplyOnce();", StringComparison.Ordinal) && modEntry.Contains("HextechMeditationDefaultDisable.ApplyOnce();", StringComparison.Ordinal), "ModEntry runs enemy Gambit and player Meditation one-time migrations");
		Check(migration.Contains("DisabledPlayerRuneIds", StringComparison.Ordinal) && migration.Contains("AddToDisabledPlayerRuneIds(disabled)", StringComparison.Ordinal) && migration.Contains("SaveRuneConfigurationSnapshot(snapshot)", StringComparison.Ordinal), "147 migration writes disabled_player_rune_ids via config snapshot");
		Check(migration.Contains("File.Exists(marker)", StringComparison.Ordinal) && migration.Contains("File.WriteAllText(marker", StringComparison.Ordinal), "147 migration persists a one-time marker");
		Check(migration.Contains("HextechRunesrzdiy220.Tests", StringComparison.Ordinal), "147 migration skips the offline test process");

		foreach (string error in errors)
		{
			yield return error;
		}
	}
}
