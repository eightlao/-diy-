using System.Text.Json;

namespace HextechRunesrzdiy220.Tests;

internal static partial class Program
{
	/// <summary>
	/// round258 回归：天灾法师的召唤血量池——仅统计持有者自己的奥斯提通过本海克斯实际获得的整数召唤生命；
	/// 每回合结束池保留 floor(池×20%)，并把减少值从持有者奥斯提当前生命中扣除（80% 损失，向下取整）；
	/// 战斗开始、持有者/奥斯提死亡、回合结束无存活奥斯提时重置；11 语文案与 80%/20% 口径同步。
	/// </summary>
	private static IEnumerable<string> CheckRound258Rules()
	{
		List<string> errors = [];
		void Check(bool ok, string label, string detail = "")
		{
			if (!ok)
			{
				errors.Add("round258: " + label + (detail.Length > 0 ? " :: " + detail : ""));
			}
		}

		string root = FindPackageDirectory();
		string Read(string relative) => File.ReadAllText(Path.Combine(root, relative));
		string source = Read(Path.Combine("src", "Runes", "CalamityMageRune.cs"));

		// 1) 数值：70% 最大生命改为 80% 血量池损失，池保留 20%。
		Check(CalamityMageRune.OstyHpLossPercent == 80m, "Calamity Mage loss percent is 80");
		Check(!source.Contains("70m", StringComparison.Ordinal) && !source.Contains("70%", StringComparison.Ordinal), "Calamity Mage source no longer uses old 70%");
		Check(source.Contains("new DynamicVar(\"OstyHpLossPercent\", OstyHpLossPercent)", StringComparison.Ordinal) && source.Contains("new DynamicVar(\"OstyHpLossPercent\", 80m)", StringComparison.Ordinal) == false, "DynamicVar uses 80m constant");

		// 2) 入池：实际召唤结果向下取整（与 Osty MaxHp/Heal 的整数截断一致），非正值不入池。
		(decimal Summon, decimal Gain)[] gainCases = [(-5m, 0m), (0m, 0m), (0.5m, 0m), (1m, 1m), (5m, 5m), (7.5m, 7m), (10m, 10m), (15.9m, 15m)];
		foreach ((decimal summon, decimal expected) in gainCases)
		{
			decimal actual = CalamityMageRune.PoolGainFromSummon(summon);
			Check(actual == expected, $"PoolGainFromSummon({summon}) expected {expected}, got {actual}");
		}

		// 3) 回合结束结算：池保留 floor(pool×0.2)，损失=原池-保留（即80%并向下取整 remainder）。
		(decimal Pool, decimal Retained, decimal Loss)[] settleCases = [
			(0m, 0m, 0m), (1m, 0m, 1m), (2m, 0m, 2m), (4m, 0m, 4m), (5m, 1m, 4m), (6m, 1m, 5m),
			(10m, 2m, 8m), (11m, 2m, 9m), (23m, 4m, 19m), (100m, 20m, 80m), (101m, 20m, 81m)
		];
		foreach ((decimal pool, decimal expectedRetained, decimal expectedLoss) in settleCases)
		{
			(decimal retained, decimal loss) = CalamityMageRune.SettleTurnEndPool(pool, CalamityMageRune.OstyHpLossPercent);
			Check(retained == expectedRetained && loss == expectedLoss, $"SettleTurnEndPool({pool}) expected ({expectedRetained},{expectedLoss}), got ({retained},{loss})");
			Check(retained + loss == pool, $"SettleTurnEndPool({pool}) conservation");
			Check(retained == Math.Floor(pool * 0.2m), $"SettleTurnEndPool({pool}) retained is floor(pool*0.2)");
		}
		Check(CalamityMageRune.SettleTurnEndPool(10m, 0m) == (10m, 0m), "0% loss retains the whole pool");
		Check(CalamityMageRune.SettleTurnEndPool(10m, 100m) == (0m, 10m), "100% loss empties the pool");
		Check(CalamityMageRune.SettleTurnEndPool(10m, -5m) == (10m, 0m), "negative loss clamps to 0%");
		Check(CalamityMageRune.SettleTurnEndPool(10m, 150m) == (0m, 10m), "over-100 loss clamps to 100%");

		// 4) 池跨回合保留 20% 并继续衰减；同一回合多次损失累加。
		decimal poolState = 0m;
		poolState += CalamityMageRune.PoolGainFromSummon(10m);
		(decimal r1, decimal l1) = CalamityMageRune.SettleTurnEndPool(poolState, CalamityMageRune.OstyHpLossPercent);
		poolState = r1;
		Check(r1 == 2m && l1 == 8m, "turn 1: 10 summon -> pool 2, Osty loses 8");
		poolState += CalamityMageRune.PoolGainFromSummon(10m);
		decimal pre2 = poolState;
		(decimal r2, decimal l2) = CalamityMageRune.SettleTurnEndPool(poolState, CalamityMageRune.OstyHpLossPercent);
		poolState = r2;
		Check(pre2 == 12m && r2 == 2m && l2 == 10m, "turn 2: 2 carried + 10 new = 12 -> pool 2, Osty loses 10");
		(decimal r3, decimal l3) = CalamityMageRune.SettleTurnEndPool(poolState, CalamityMageRune.OstyHpLossPercent);
		poolState = r3;
		Check(r3 == 0m && l3 == 2m, "turn 3: no new summon, carried 2 fully decays");
		Check(l1 + l2 + l3 == 20m, "persistent pool total loss equals total gained summon (8+10+2=20)");
		Check(CalamityMageRune.PoolGainFromSummon(3m) + CalamityMageRune.PoolGainFromSummon(4m) + CalamityMageRune.PoolGainFromSummon(5m) == 12m, "multiple losses in one turn accumulate");

		// 5) 接线：只把持有者自己的实际召唤结果入池；回合结束按池结算而非旧的最大生命公式；适用重置时机。
		int summonCall = source.IndexOf("SummonResult summon = await OstyCmd.Summon(choiceContext, player, -delta, this);", StringComparison.Ordinal);
		int ownerCheck = source.IndexOf("if (player == Owner && summon.Creature != null)", StringComparison.Ordinal);
		int poolAdd = source.IndexOf("_summonHpPool += PoolGainFromSummon(summon.Amount);", StringComparison.Ordinal);
		Check(summonCall >= 0 && ownerCheck > summonCall && poolAdd > ownerCheck, "after enemy HP loss: summon all players, only owner actual summon result enters pool");
		Check(source.Contains("Where(static player => player.Creature is { IsAlive: true, CombatState: not null })", StringComparison.Ordinal) && source.Contains("OrderBy(static player => player.NetId)", StringComparison.Ordinal), "all alive players still receive ordered summons");
		Check(source.Contains("Summoning.IsActive", StringComparison.Ordinal) && source.Contains("HextechScopedDepthGuard Summoning", StringComparison.Ordinal), "summon recursion guard retained");
		int stepStart = source.IndexOf("if (_summonHpPool <= 0m)", StringComparison.Ordinal);
		int stepOsty = source.IndexOf("if (Owner.Osty is not { IsAlive: true } osty)", StringComparison.Ordinal);
		int stepSettle = source.IndexOf("SettleTurnEndPool(previousPool, DynamicVars[\"OstyHpLossPercent\"].BaseValue)", StringComparison.Ordinal);
		int stepAssign = source.IndexOf("_summonHpPool = retained;", StringComparison.Ordinal);
		int stepDamage = source.IndexOf("await CreatureCmd.Damage(choiceContext, osty, hpLoss, ValueProp.Unblockable | ValueProp.Unpowered, null, null);", StringComparison.Ordinal);
		Check(stepStart >= 0 && stepOsty > stepStart && stepSettle > stepOsty && stepAssign > stepSettle && stepDamage > stepAssign, "turn end order: nonempty pool -> alive Osty -> settle -> assign retained -> damage Osty");
		Check(!source.Contains("osty.MaxHp *", StringComparison.Ordinal) && !source.Contains("OstyHpLossPercent\"].BaseValue / 100m", StringComparison.Ordinal), "turn end no longer damages by 70% Max HP formula");
		Check(source.Contains("PackLog.Info(LogTag, $\"Turn-end settlement: pool", StringComparison.Ordinal), "turn-end settlement logs old/new pool and HP loss");
		Check(source.Contains("public override Task BeforeCombatStart()", StringComparison.Ordinal) && source.Contains("ResetPool(\"combat start\")", StringComparison.Ordinal), "pool resets at combat start");
		Check(source.Contains("public override Task AfterDeath(", StringComparison.Ordinal) && source.Contains("target == Owner.Creature || (target.PetOwner == Owner && target.Monster is Osty)", StringComparison.Ordinal) && source.Contains("if (!wasRemovalPrevented", StringComparison.Ordinal), "pool resets on actual owner/Osty death, not prevented death");
		Check(source.Contains("ResetPool(\"Osty not alive at turn end\")", StringComparison.Ordinal) && source.Contains("ResetPool(\"owner dead at turn end\")", StringComparison.Ordinal), "pool clears when no live Osty/owner at turn end");
		Check(source.Contains("using MegaCrit.Sts2.Core.Models.Monsters;", StringComparison.Ordinal) && source.Contains("target.Monster is Osty", StringComparison.Ordinal), "Osty type/identity checked");

		// 6) 11 语描述：80% 损失 + 20% 结算后保留，旧 70% 清理；不残留旧“最大生命70%”口径。
		string[] languages = ["ara", "eng", "esp", "fra", "jpn", "kor", "ptb", "rus", "spa", "tha", "zhs"];
		foreach (string language in languages)
		{
			string path = Path.Combine(root, "assets", "localization", language, "relics.json");
			using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
			string text = document.RootElement.GetProperty("CALAMITY_MAGE_RUNE.description").GetString() ?? "";
			Check(text.Contains("[blue]80%[/blue]", StringComparison.Ordinal) && text.Contains("[blue]20%[/blue]", StringComparison.Ordinal) && !text.Contains("[blue]70%[/blue]", StringComparison.Ordinal) && !text.Contains("70 %", StringComparison.Ordinal), $"Calamity Mage localization {language} uses 80%/20% and no 70%", text);
		}
		string zhs = Read(Path.Combine("assets", "localization", "zhs", "relics.json"));
		Check(zhs.Contains("失去通过该海克斯获得的[gold]召唤[/gold]值[blue]80%[/blue]的生命", StringComparison.Ordinal) && zhs.Contains("每次结算后该召唤值剩余[blue]20%[/blue]", StringComparison.Ordinal), "zhs description matches 80% gained-summon loss and 20% residual");

		foreach (string error in errors)
		{
			yield return error;
		}
	}
}
