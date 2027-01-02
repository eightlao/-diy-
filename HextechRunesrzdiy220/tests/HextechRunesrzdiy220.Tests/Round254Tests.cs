namespace HextechRunesrzdiy220.Tests;

internal static partial class Program
{
	/// <summary>
	/// round254/255 回归：巨型产业（063）初始进货每格独立 1/3 判定先古；三格全空时均匀强制 1 格保底，
	/// 因此每店至少 1 个、允许 2～3 个（P(3)=1/27）。补货格基础 1/3，货架无其他先古时强制保底；
	/// 会员卡 115 特殊商店与随机锻造器/hextech 条目的优先与豁免由 Round255Tests 覆盖。
	/// </summary>
	private static IEnumerable<string> CheckRound254Rules()
	{
		List<string> errors = [];
		void Check(bool ok, string label, string detail = "")
		{
			if (!ok)
			{
				errors.Add("round254: " + label + (detail.Length > 0 ? " :: " + detail : ""));
			}
		}

		string root = FindPackageDirectory();
		string Read(string relative) => File.ReadAllText(Path.Combine(root, relative));
		string source = Read(Path.Combine("src", "Runes", "RzdiyHex063Rune.cs"));
		string patchesDocs = Read(Path.Combine("docs", "patches.md"));

		// 1) 货位与保底掩码。
		Check(RzdiyHex063Rune.RelicSlotCount == 3, "giant industry expects the 3 vanilla relic slots");
		for (int selected = 0; selected < 3; selected++)
		{
			bool[] mask = RzdiyHex063Rune.BuildAncientSlotMask(selected);
			Check(mask.Length == 3 && mask.Count(static s => s) == 1 && mask[selected], $"pity slot {selected} mask has exactly one ancient");
			Check(Enumerable.Range(0, 3).All(slot => mask[slot] == (slot == selected)), $"pity slot {selected} mask marks only that slot");
		}
		Check(RzdiyHex063Rune.BuildAncientSlotMask(-1).All(static s => !s), "out-of-range pity slot returns empty mask");

		// 2) 单格基础判定独立 1/3（9000 个固定种子，三格各约 3000）。
		int[] rollHits = new int[3];
		const int samples = 9000;
		for (int i = 0; i < samples; i++)
		{
			string seed = $"round254-seed-{i:D4}";
			for (int slot = 0; slot < 3; slot++)
			{
				if (RzdiyHex063Rune.RollAncientSlot(seed, "slot:0", 1, 10, slot))
				{
					rollHits[slot]++;
				}
			}
		}
		for (int slot = 0; slot < 3; slot++)
		{
			Check(rollHits[slot] >= 2700 && rollHits[slot] <= 3300, $"slot {slot} base roll is approximately 1/3", $"hits={rollHits[slot]} all={string.Join(",", rollHits)}");
		}

		// 3) 初始进货：三格全空时强制保底，同时保留 2～3 个先古的可能。
		int[] counts = new int[4];
		int[] finalSlotHits = new int[3];
		HashSet<string> patterns = [];
		for (int i = 0; i < samples; i++)
		{
			string seed = $"round254-seed-{i:D4}";
			bool[] mask = RzdiyHex063Rune.BuildStockAncientSlotMask(seed, "slot:0", 1, 10);
			int n = mask.Count(static s => s);
			counts[n]++;
			for (int slot = 0; slot < 3; slot++)
			{
				if (mask[slot])
				{
					finalSlotHits[slot]++;
				}
			}
			patterns.Add(string.Concat(mask.Select(static s => s ? "1" : "0")));
		}
		Check(counts[0] == 0, "every shop has at least one ancient after pity", $"counts={string.Join(",", counts)}");
		Check(counts[1] >= 6300 && counts[1] <= 7000, "about 74% of shops have exactly one ancient", $"counts={string.Join(",", counts)}");
		Check(counts[2] >= 1750 && counts[2] <= 2250, "about 22% of shops have two ancients", $"counts={string.Join(",", counts)}");
		Check(counts[3] >= 230 && counts[3] <= 450, "small nonzero chance of three ancients (~1/27)", $"counts={string.Join(",", counts)}");
		Check(counts.Sum() == samples, "stock counts cover all samples");
		for (int slot = 0; slot < 3; slot++)
		{
			Check(finalSlotHits[slot] >= 3500 && finalSlotHits[slot] <= 4300, $"slot {slot} overall ancient chance is about 35/81 with pity", $"hits={finalSlotHits[slot]} all={string.Join(",", finalSlotHits)}");
		}
		Check(patterns.Count >= 5, "stock masks vary across seeds", $"patterns={string.Join(",", patterns.OrderBy(static p => p))}");
		for (int i = 0; i < 25; i++)
		{
			string seed = $"round254-seed-{i:D4}";
			Check(RzdiyHex063Rune.BuildStockAncientSlotMask(seed, "slot:0", 1, 10).SequenceEqual(RzdiyHex063Rune.BuildStockAncientSlotMask(seed, "slot:0", 1, 10)), $"stock mask deterministic for seed {seed}");
		}

		// 4) 补货：基础 1/3；未命中但货架无其他先古时强制保底。
		Check(RzdiyHex063Rune.ShouldRestockAncientSlot(true, 0), "restock hit with no other ancient restocks ancient");
		Check(RzdiyHex063Rune.ShouldRestockAncientSlot(true, 2), "restock hit with other ancients can add another ancient");
		Check(RzdiyHex063Rune.ShouldRestockAncientSlot(false, 0), "restock miss forces pity when no other ancient remains");
		Check(!RzdiyHex063Rune.ShouldRestockAncientSlot(false, 1), "restock miss with another ancient keeps vanilla restock");
		Check(!RzdiyHex063Rune.ShouldRestockAncientSlot(false, 2), "restock miss with two other ancients keeps vanilla restock");
		int restockHits = 0;
		for (int i = 0; i < samples; i++)
		{
			if (RzdiyHex063Rune.RollRestockAncient($"round254-restock-{i:D4}", "slot:0", 1, 10, "0", i % 7, 100 + i))
			{
				restockHits++;
			}
		}
		Check(restockHits >= 2700 && restockHits <= 3300, "restock base roll is approximately 1/3", $"hits={restockHits}");

		// 5) 源码与文档接线。
		int stockStart = source.IndexOf("private static class StockPatch", StringComparison.Ordinal);
		int restockStart = source.IndexOf("private static class RestockPatch", StringComparison.Ordinal);
		string stockBody = stockStart >= 0 && restockStart > stockStart ? source[stockStart..restockStart] : "";
		string restockBody = restockStart >= 0 ? source[restockStart..] : "";
		Check(stockBody.Contains("BuildStockAncientSlotMask(", StringComparison.Ordinal) && !stockBody.Contains("BuildAncientSlotMask(ancientSlot)", StringComparison.Ordinal), "stock uses independent rolls with all-miss pity mask");
		Check(source.Contains("\"rdiy-hex063-stock-roll\"", StringComparison.Ordinal) && source.Contains("\"rdiy-hex063-restock-roll\"", StringComparison.Ordinal), "stock and restock base rolls use stable salts");
		Check(restockBody.Contains("RollRestockAncient(", StringComparison.Ordinal) && restockBody.Contains("ShouldRestockAncientSlot(", StringComparison.Ordinal) && restockBody.Contains("otherAncients", StringComparison.Ordinal), "restock wires 1/3 roll and shelf-based pity");
		Check(restockBody.Contains("rdiy-hex063-restock-ancient", StringComparison.Ordinal) && restockBody.Contains("ShouldApplyGiantIndustryRestock(", StringComparison.Ordinal), "restock picks ancient and applies 115/managed guard");
		Check(source.Contains("NeowRelics.Contains(relic.Id) ? (100, 250) : (500, 888)", StringComparison.Ordinal), "price ranges remain 100-250 / 500-888");
		Check(patchesDocs.Contains("三格各自独立 1/3", StringComparison.Ordinal) && patchesDocs.Contains("三格全空时均匀强制 1 格", StringComparison.Ordinal) && patchesDocs.Contains("补货时该格基础 1/3", StringComparison.Ordinal) && patchesDocs.Contains("强制补先古", StringComparison.Ordinal), "patches.md documents independent 1/3 and pity rules");

		foreach (string error in errors)
		{
			yield return error;
		}
	}
}