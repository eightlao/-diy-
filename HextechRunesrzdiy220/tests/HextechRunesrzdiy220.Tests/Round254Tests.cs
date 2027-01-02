using MegaCrit.Sts2.Core.Entities.Relics;

namespace HextechRunesrzdiy220.Tests;

internal static partial class Program
{
	/// <summary>
	/// round254 回归：巨型产业（063）原先三格各自独立 1/3，会出现 0～3 个先古遗物；
	/// 用户要求每个遗物栏仍有均等 1/3 概率出先古，且每个商店至少有一个先古遗物。
	/// 对 3 个货位，若每格边际概率均为 1/3 且保证至少 1 个，则只能恰好 1 个：
	/// 因此在 3 格中等概率选 1 格为先古（每格 1/3），其余按原版；买走先古后的补货继续补先古。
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

		// 1) 配置固定为原版 3 个遗物货位；每格等概率 1/3。
		Check(RzdiyHex063Rune.RelicSlotCount == 3, "giant industry expects the 3 vanilla relic slots");
		for (int selected = 0; selected < RzdiyHex063Rune.RelicSlotCount; selected++)
		{
			bool[] mask = RzdiyHex063Rune.BuildAncientSlotMask(selected);
			Check(mask.Length == 3 && mask.Count(static selectedSlot => selectedSlot) == 1 && mask[selected], $"slot {selected} mask has exactly one ancient slot");
			Check(Enumerable.Range(0, 3).All(slot => mask[slot] == (slot == selected)), $"slot {selected} mask marks only that slot");
		}
		Check(RzdiyHex063Rune.BuildAncientSlotMask(-1).All(static selectedSlot => !selectedSlot), "out-of-range slot falls back to no ancient mask");

		// 2) 三格等概率：固定玩家/幕/楼层，遍历 9000 个种子，三个下标都应在期望 3000 的宽容区间内。
		int[] counts = new int[3];
		const int samples = 9000;
		string? firstSeedSlot = null;
		int varyingSeeds = 0;
		for (int i = 0; i < samples; i++)
		{
			string seed = $"round254-seed-{i:D4}";
			int slot = RzdiyHex063Rune.PickAncientSlotIndex(seed, "slot:0", 1, 10);
			Check(slot >= 0 && slot < 3, $"slot index in range for seed {seed}");
			counts[slot]++;
			if (firstSeedSlot == null) firstSeedSlot = slot.ToString();
			else if (firstSeedSlot != slot.ToString()) varyingSeeds++;
			if (i < 25)
			{
				Check(slot == RzdiyHex063Rune.PickAncientSlotIndex(seed, "slot:0", 1, 10), $"slot selection deterministic for seed {seed}");
			}
		}
		for (int slot = 0; slot < 3; slot++)
		{
			Check(counts[slot] >= 2700 && counts[slot] <= 3300, $"slot {slot} is approximately 1/3 of {samples} seeds", $"count={counts[slot]} all={string.Join(",", counts)}");
		}
		Check(varyingSeeds > 0, "different seeds vary the chosen slot");

		// 3) 补货：只有买走先古遗物才继续补先古；普通/随机锻造器/未知条目交给原版或本体补丁。
		Check(RzdiyHex063Rune.ShouldRestockAncient(RelicRarity.Ancient), "ancient purchase restocks ancient");
		foreach (RelicRarity rarity in new[] { RelicRarity.Common, RelicRarity.Uncommon, RelicRarity.Rare, RelicRarity.Shop, RelicRarity.Starter, RelicRarity.Event })
		{
			if (rarity != RelicRarity.Ancient) Check(!RzdiyHex063Rune.ShouldRestockAncient(rarity), $"non-ancient rarity {rarity} restocks normally");
		}
		Check(!RzdiyHex063Rune.ShouldRestockAncient(null), "null model restocks normally");

		// 4) 源码接线：初始只选一个先古货位；不再存在逐格独立 1/3 或补货 1/3 判定。
		Check(source.Contains("PickAncientSlotIndex(runState.Rng.StringSeed", StringComparison.Ordinal) && source.Contains("BuildAncientSlotMask(ancientSlot)", StringComparison.Ordinal), "StockPatch selects one uniform ancient slot");
		Check(source.Contains("HextechStableRandom.IndexFromRawParts", StringComparison.Ordinal) && source.Contains("rdiy-hex063-ancient-slot", StringComparison.Ordinal), "slot selection uses stable random raw parts");
		Check(!source.Contains("RollsAncientSlot", StringComparison.Ordinal) && !source.Contains("rdiy-hex063-stock-roll", StringComparison.Ordinal) && !source.Contains("rdiy-hex063-restock-roll", StringComparison.Ordinal), "old independent per-slot 1/3 rolls removed");
		Check(source.Contains("!ShouldRestockAncient(__instance.Model?.Rarity)", StringComparison.Ordinal) && source.Contains("rdiy-hex063-restock-ancient", StringComparison.Ordinal), "RestockPatch only replaces the purchased ancient slot");
		Check(source.Contains("RzdiyHex115Rune.IsInSpecialShop()", StringComparison.Ordinal) && source.Contains("IsHextechManagedEntry(__instance.Model)", StringComparison.Ordinal), "Membership special shop and hextech-managed entries remain excluded");
		Check(source.Contains("NeowRelics.Contains(relic.Id) ? (100, 250) : (500, 888)", StringComparison.Ordinal), "price ranges remain 100-250 / 500-888");
		Check(patchesDocs.Contains("rune.rzdiy-063.stock", StringComparison.Ordinal) && patchesDocs.Contains("三格等概率选 1 个先古货位", StringComparison.Ordinal) && patchesDocs.Contains("买走的是非 hextech 的先古遗物", StringComparison.Ordinal), "patches.md documents the new stock/restock conditions");

		foreach (string error in errors)
		{
			yield return error;
		}
	}
}
