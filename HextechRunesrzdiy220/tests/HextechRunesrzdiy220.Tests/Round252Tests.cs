using System.Text.Json;
using System.Text.RegularExpressions;
using HextechRunes;
using HextechRunesrzdiy220;
using MegaCrit.Sts2.Core.Models.Cards;

namespace HextechRunesrzdiy220.Tests;

internal static partial class Program
{
	/// <summary>
	/// round252 回归：牌库升级类海克斯的「拾起时补 1 张牌」说明由原版选择界面 footer 负责，H/块/11 语不再写补牌句。
	/// 0.1.0 迁移时仅「升级：痛殴」回退为在描述里写补牌句，且 ThrashUpgradeRune 没有接入升级 footer。
	/// 本轮修复并全量扫描其余升级类海克斯与 11 语。
	/// </summary>
	private static IEnumerable<string> CheckRound252Rules()
	{
		List<string> errors = [];
		void Check(bool ok, string label)
		{
			if (!ok)
			{
				errors.Add("round252: " + label);
			}
		}

		string root = FindPackageDirectory();
		string Read(string relative) => File.ReadAllText(Path.Combine(root, relative));
		string thrashSource = Read(Path.Combine("src", "Runes", "ThrashUpgradeRune.cs"));

		// 1) 痛殴升级符文接入原版升级基类：标准发 1 张牌 + 选择 footer；不再自己写发牌。
		Check(typeof(ThrashUpgradeRune).BaseType == typeof(CardUpgradeRuneBase<Thrash>), "ThrashUpgradeRune derives from CardUpgradeRuneBase<Thrash>");
		Check(typeof(ThrashUpgradeRune).GetInterfaces().Any(static i => i.Name == "IHextechSelectionFooterProvider"), "ThrashUpgradeRune provides the upgrade selection footer");
		Check(typeof(ThrashUpgradeRune).GetMethod("GetSelectionFooterText")?.DeclaringType == typeof(CardUpgradeRuneBase<Thrash>), "ThrashUpgradeRune uses base footer (1 card) rather than a stale override");
		Check(thrashSource.Contains("CardUpgradeRuneBase<Thrash>", StringComparison.Ordinal), "Thrash source derives from CardUpgradeRuneBase<Thrash>");
		Check(thrashSource.Contains("await base.AfterObtained()", StringComparison.Ordinal), "Thrash source calls base.AfterObtained for the standard grant");
		Check(!thrashSource.Contains("CreateCard<Thrash>", StringComparison.Ordinal) && !thrashSource.Contains("SaveManager", StringComparison.Ordinal), "Thrash source no longer duplicates card creation/preview logic");
		Check(thrashSource.Contains("AfterCardPlayedLate", StringComparison.Ordinal) && thrashSource.Contains("PileType.Draw, CardPilePosition.Top", StringComparison.Ordinal), "Thrash return-to-draw-top behavior retained");
		Check(Read(Path.Combine("src", "Runes", "RzdiyHex150_164Runes.cs")).Contains("rzdiyHex161Rune.selectionFooter", StringComparison.Ordinal), "Perfected Strike still overrides footer with 3 cards");

		// 2) 11 语：升级类海克斯描述不得再含“拾起时补牌”句；痛殴 11 语逐字等于去句后的文本。
		string[] langs = ["zhs", "eng", "jpn", "kor", "ara", "esp", "fra", "ptb", "rus", "spa", "tha"];
		string[] upgradeKeys = ["THRASH_UPGRADE_RUNE", "RZDIY_HEX022_RUNE", "RZDIY_HEX029_RUNE", "RZDIY_HEX090_RUNE", "RZDIY_HEX143_RUNE", "RZDIY_HEX154_RUNE", "RZDIY_HEX155_RUNE", "RZDIY_HEX161_RUNE", "RZDIY_HEX162_RUNE", "RZDIY_HEX164_RUNE"];
		Regex pickupClause = new("拾起时|获得时，将|Upon pickup|When obtained|取得時|獲得時|획득 시|عند الالتقاط|Al recoger|Al obtener|Lorsque vous obtenez|À l.obtention|Ao coletar|Ao obter|При получении|เมื่อรับมา|เมื่อได้รับ", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
		Dictionary<string, string> thrashExpected = new()
		{
			["zhs"] = "你的[gold]痛殴[/gold]打出后，会放到你的[gold]抽牌堆[/gold]顶部。",
			["eng"] = "After you play [gold]Thrash[/gold], put it on top of your [gold]Draw Pile[/gold].",
			["jpn"] = "[gold]滅多打ち[/gold]をプレイした後、それを[gold]山札[/gold]の一番上に置く。",
			["kor"] = "[gold]난타[/gold]를 사용한 후, 그 카드를 [gold]뽑을 카드 더미[/gold] 맨 위에 놓습니다.",
			["ara"] = "بعد أن تلعب [gold]هياج[/gold]، ضعها فوق [gold]كومة السحب[/gold].",
			["esp"] = "Después de jugar [gold]Golpiza[/gold], la colocas en la parte superior del [gold]mazo de robo[/gold].",
			["fra"] = "Après avoir joué [gold]Furie[/gold], placez-la sur le dessus de votre [gold]Pioche[/gold].",
			["ptb"] = "Após jogar [gold]Espancar[/gold], coloque-a no topo da sua [gold]Pilha de Compra[/gold].",
			["rus"] = "После розыгрыша [gold]«Неистовство»[/gold] кладется на верх [gold]стопки добора[/gold].",
			["spa"] = "Después de jugar [gold]Paliza[/gold], colócala en la parte superior de tu [gold]Pila de robo[/gold].",
			["tha"] = "หลังจากเล่น[gold]กระหน่ำหวด[/gold] วางไว้บนสุดของ[gold]กองจั่ว[/gold]",
		};
		foreach (string lang in langs)
		{
			Dictionary<string, string> entries;
			try
			{
				entries = JsonSerializer.Deserialize<Dictionary<string, string>>(Read(Path.Combine("assets", "localization", lang, "relics.json"))) ?? [];
			}
			catch (JsonException ex)
			{
				Check(false, $"{lang}/relics.json invalid: {ex.Message}");
				continue;
			}

			foreach (string key in upgradeKeys)
			{
				if (!entries.TryGetValue(key + ".description", out string? desc) || string.IsNullOrWhiteSpace(desc))
				{
					Check(false, $"{lang} missing {key}.description");
					continue;
				}

				Check(!pickupClause.IsMatch(desc), $"{lang} {key} description must not contain a pickup/add-card clause: {desc}");
			}

			Check(entries.TryGetValue("THRASH_UPGRADE_RUNE.description", out string? thrash) && thrash == thrashExpected[lang], $"{lang} THRASH_UPGRADE_RUNE.description exact new text");
			Check(entries.TryGetValue("THRASH_UPGRADE_RUNE.title", out string? title) && title.Length > 0, $"{lang} THRASH_UPGRADE_RUNE.title present");
		}

		foreach (string error in errors)
		{
			yield return error;
		}
	}
}