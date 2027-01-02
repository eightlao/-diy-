namespace HextechRunesrzdiy220.Tests;

internal static partial class Program
{
	/// <summary>
	/// round255 回归：会员卡（115）的特殊商店判定优先于巨型产业（063）的先古保底；
	/// 同时修复原版会员卡/信使折扣在 063 固定先古价之前生效时被吞掉的顺序问题。
	/// </summary>
	private static IEnumerable<string> CheckRound255Rules()
	{
		List<string> errors = [];
		void Check(bool ok, string label, string detail = "")
		{
			if (!ok)
			{
				errors.Add("round255: " + label + (detail.Length > 0 ? " :: " + detail : ""));
			}
		}

		string root = FindPackageDirectory();
		string Read(string relative) => File.ReadAllText(Path.Combine(root, relative));
		string source = Read(Path.Combine("src", "Runes", "RzdiyHex063Rune.cs"));
		string normalized = source.Replace("\r\n", "\n");
		string shopSource = Read(Path.Combine("src", "Runes", "RzdiyHex115Rune.Shop.cs"));
		string patchesDocs = Read(Path.Combine("docs", "patches.md"));

		// 1) 115 特殊商店判定优先：无论是否持有 063，特殊商店内都不接管进货/补货；hextech 条目也豁免。
		Check(!RzdiyHex063Rune.ShouldApplyGiantIndustryStock(false, false), "normal shop without 063 does not apply");
		Check(RzdiyHex063Rune.ShouldApplyGiantIndustryStock(true, false), "normal shop with 063 applies");
		Check(!RzdiyHex063Rune.ShouldApplyGiantIndustryStock(false, true), "115 special shop blocks stock even without 063");
		Check(!RzdiyHex063Rune.ShouldApplyGiantIndustryStock(true, true), "115 special shop priority overrides 063 stock");
		Check(RzdiyHex063Rune.ShouldApplyGiantIndustryRestock(true, false, false), "normal shop with 063 restocks via 063 logic");
		Check(!RzdiyHex063Rune.ShouldApplyGiantIndustryRestock(false, false, false), "normal shop without 063 does not restock via 063");
		Check(!RzdiyHex063Rune.ShouldApplyGiantIndustryRestock(true, true, false), "115 special shop priority overrides 063 restock");
		Check(!RzdiyHex063Rune.ShouldApplyGiantIndustryRestock(true, false, true), "hextech-managed entries are exempt from 063 restock");

		// 2) 063 源码顺序：115 判定先于逐格 1/3 判定/先古池读取，且两个补丁都接入优先级规则。
		int stockStart = source.IndexOf("private static class StockPatch", StringComparison.Ordinal);
		int restockStart = source.IndexOf("private static class RestockPatch", StringComparison.Ordinal);
		Check(stockStart >= 0 && restockStart > stockStart, "063 stock and restock patches found in order");
		string stockBody = stockStart >= 0 && restockStart > stockStart ? source[stockStart..restockStart] : "";
		string restockBody = restockStart >= 0 ? source[restockStart..] : "";
		int stock115 = stockBody.IndexOf("RzdiyHex115Rune.IsInSpecialShop()", StringComparison.Ordinal);
		int stockRolls = stockBody.IndexOf("BuildStockAncientSlotMask(", StringComparison.Ordinal);
		Check(stock115 >= 0 && stockRolls >= 0 && stock115 < stockRolls, "063 stock evaluates 115 priority before independent ancient rolls");
		Check(stockBody.Contains("ShouldApplyGiantIndustryStock(player.GetRelic<RzdiyHex063Rune>() != null, isMemberCardSpecialShop)", StringComparison.Ordinal), "063 stock uses Member Card priority helper");
		int restock115 = restockBody.IndexOf("RzdiyHex115Rune.IsInSpecialShop()", StringComparison.Ordinal);
		int restockAncient = restockBody.IndexOf("GetAncientRelicsForSale(", StringComparison.Ordinal);
		int restockRoll = restockBody.IndexOf("RollRestockAncient(", StringComparison.Ordinal);
		int restockHelper = restockBody.IndexOf("ShouldApplyGiantIndustryRestock(", StringComparison.Ordinal);
		int restockOwned = restockBody.IndexOf("player.GetRelic<RzdiyHex063Rune>() != null", StringComparison.Ordinal);
		Check(restock115 >= 0 && restockAncient >= 0 && restockRoll >= 0 && restock115 < restockAncient && restock115 < restockRoll, "063 restock evaluates 115 priority before roll/ancient pool");
		Check(restockHelper >= 0 && restockOwned > restockHelper, "063 restock applies 115/managed guard before 063 ownership inside helper call");
		Check(restockBody.Contains("ShouldRestockAncientSlot(", StringComparison.Ordinal) && restockBody.Contains("otherAncients", StringComparison.Ordinal), "063 restock wires shelf-based pity");

		// 3) 115 进店二次清理后补足 3 个商店遗物；FillSlot 仍强制商店稀有度。
		int enteredStart = shopSource.IndexOf("private static class MerchantEnteredPatch", StringComparison.Ordinal);
		int enteredEnd = enteredStart >= 0 ? shopSource.IndexOf("private static class RestockRarityPatch", StringComparison.Ordinal) : -1;
		string enteredBody = enteredStart >= 0 && enteredEnd > enteredStart ? shopSource[enteredStart..enteredEnd] : "";
		Check(enteredBody.Contains("RemoveOtherGoods(inventory)", StringComparison.Ordinal) && enteredBody.Contains("FillRelicSlots(inventory)", StringComparison.Ordinal), "115 MerchantEntered removes non-shop goods and refills 3 shop relics");
		Check(shopSource.Contains("while (entries.Count < RelicSlots)", StringComparison.Ordinal) && shopSource.Contains("rarity = RelicRarity.Shop;", StringComparison.Ordinal), "115 fills three shop relics and FillSlot still forces shop rarity");

		// 4) 原版会员卡/信使折扣在 063 之前生效时不被固定价吞掉；063 之后的折扣仍由原版叠加。
		Check(RzdiyHex063Rune.ApplyPriorMerchantModifiers(700, 1000m, 1000) == 700m, "no prior discount keeps 063 base price");
		Check(RzdiyHex063Rune.ApplyPriorMerchantModifiers(700, 500m, 1000) == 350m, "Membership Card 50% before 063 is preserved");
		Check(RzdiyHex063Rune.ApplyPriorMerchantModifiers(700, 800m, 1000) == 560m, "Courier 20% before 063 is preserved");
		Check(RzdiyHex063Rune.ApplyPriorMerchantModifiers(700, 400m, 1000) == 280m, "Membership Card + Courier before 063 are preserved");
		Check(RzdiyHex063Rune.ApplyPriorMerchantModifiers(700, 800m, 1000) * 0.5m == 280m, "Courier before 063 and Membership Card after 063 end at the same price");
		Check(RzdiyHex063Rune.ApplyPriorMerchantModifiers(700, 500m, 1000) * 0.8m == 280m, "Membership Card before 063 and Courier after 063 end at the same price");
		Check(RzdiyHex063Rune.ApplyPriorMerchantModifiers(700, 0m, 1000) == 0m, "prior free price remains free");
		Check(RzdiyHex063Rune.ApplyPriorMerchantModifiers(700, 500m, 0) == 700m, "missing raw cost falls back to base price");
		Check(RzdiyHex063Rune.ApplyPriorMerchantModifiers(888, 499999999.5m, 999999999) == 444m, "vanilla ancient base cost with Membership Card halves to 444");
		Check(normalized.Contains("VanillaMembers.MerchantEntryCost", StringComparison.Ordinal) && normalized.Contains("ApplyPriorMerchantModifiers(basePrice, cost, rawCost)", StringComparison.Ordinal), "063 price uses vanilla raw cost ratio for prior discounts");
		int priceStart = normalized.IndexOf("public override decimal ModifyMerchantPrice", StringComparison.Ordinal);
		int priceEnd = priceStart >= 0 ? normalized.IndexOf("internal static decimal ApplyPriorMerchantModifiers", StringComparison.Ordinal) : -1;
		string priceBody = priceStart >= 0 && priceEnd > priceStart ? normalized[priceStart..priceEnd] : "";
		Check(priceBody.Contains("RzdiyHex115Rune.IsInSpecialShop()", StringComparison.Ordinal) && priceBody.IndexOf("ApplyPriorMerchantModifiers(basePrice", StringComparison.Ordinal) > priceBody.IndexOf("RzdiyHex115Rune.IsInSpecialShop()", StringComparison.Ordinal), "063 price also honors 115 priority");
		Check(normalized.Contains("NeowRelics.Contains(relic.Id) ? (100, 250) : (500, 888)", StringComparison.Ordinal), "063 price ranges remain 100-250 / 500-888");

		// 5) 文档记录 115 优先。
		Check(patchesDocs.Contains("会员卡", StringComparison.Ordinal) && patchesDocs.Contains("115", StringComparison.Ordinal) && patchesDocs.Contains("优先", StringComparison.Ordinal), "patches.md documents Member Card priority over Giant Industry");

		foreach (string error in errors)
		{
			yield return error;
		}
	}
}