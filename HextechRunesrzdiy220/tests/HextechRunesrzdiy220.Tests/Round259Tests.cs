using System.Text.Json;

namespace HextechRunesrzdiy220.Tests;

internal static partial class Program
{
	/// <summary>
	/// round259 回归：天灾法师的扣血效果对队友也生效，逻辑与持有者相同——
	/// 每位玩家自己的奥斯提通过本海克斯实际获得的召唤值进入该玩家独立池；
	/// 回合结束时每位结束本回合的玩家各自按 floor(池×20%) 保留并从自己的奥斯提扣除池减少值；
	/// 每人死亡/其奥斯提死亡清对应池，持有者死亡清空全部池；11 语同步「所有玩家/各自」口径。
	/// </summary>
	private static IEnumerable<string> CheckRound259Rules()
	{
		List<string> errors = [];
		void Check(bool ok, string label, string detail = "")
		{
			if (!ok)
			{
				errors.Add("round259: " + label + (detail.Length > 0 ? " :: " + detail : ""));
			}
		}

		string root = FindPackageDirectory();
		string Read(string relative) => File.ReadAllText(Path.Combine(root, relative));
		string source = Read(Path.Combine("src", "Runes", "CalamityMageRune.cs"));

		// 1) 每玩家独立池：字典按 NetId 存多池；单池字段/owner-only 接线移除。
		Check(source.Contains("private readonly Dictionary<ulong, decimal> _summonHpPools = new();", StringComparison.Ordinal), "per-player pool dictionary keyed by player NetId");
		Check(!source.Contains("private decimal _summonHpPool;", StringComparison.Ordinal) && !source.Contains("_summonHpPool +=", StringComparison.Ordinal), "single owner-only pool field removed");
		Check(!source.Contains("if (player == Owner && summon.Creature != null)", StringComparison.Ordinal) && source.Contains("if (summon.Creature != null)", StringComparison.Ordinal), "pool gain is not filtered to owner");
		int summonCall = source.IndexOf("SummonResult summon = await OstyCmd.Summon(choiceContext, player, -delta, this);", StringComparison.Ordinal);
		int gainCheck = source.IndexOf("if (summon.Creature != null)", StringComparison.Ordinal);
		int poolAdd = source.IndexOf("AddPoolGain(player, summon.Amount);", StringComparison.Ordinal);
		Check(summonCall >= 0 && gainCheck > summonCall && poolAdd > gainCheck, "each player's own actual summon result enters that player's pool");
		Check(source.Contains("Where(static player => player.Creature is { IsAlive: true, CombatState: not null })", StringComparison.Ordinal) && source.Contains("OrderBy(static player => player.NetId)", StringComparison.Ordinal), "all alive players still receive ordered summons");
		int addGain = source.IndexOf("private void AddPoolGain(Player player, decimal summoned)", StringComparison.Ordinal);
		int netIdRead = source.IndexOf("_summonHpPools.TryGetValue(player.NetId, out decimal currentPool);", StringComparison.Ordinal);
		int keyWrite = source.IndexOf("_summonHpPools[player.NetId] = PoolAfterSummon(currentPool, summoned);", StringComparison.Ordinal);
		Check(addGain >= 0 && netIdRead > addGain && keyWrite > netIdRead, "per-player gain uses that player's NetId pool entry and PoolAfterSummon");

		// 2) 多玩家池模拟：两名玩家各自 10→2→…，互不串池；PoolAfterSummon 矩阵。
		decimal ownerPool = 0m, matePool = 0m;
		ownerPool = CalamityMageRune.PoolAfterSummon(ownerPool, 10m);
		matePool = CalamityMageRune.PoolAfterSummon(matePool, 10m);
		Check(ownerPool == 10m && matePool == 10m, "owner and teammate each gain their own 10 summon pool");
		(decimal oRetained, decimal oLoss) = CalamityMageRune.SettleTurnEndPool(ownerPool, CalamityMageRune.OstyHpLossPercent);
		(decimal mRetained, decimal mLoss) = CalamityMageRune.SettleTurnEndPool(matePool, CalamityMageRune.OstyHpLossPercent);
		ownerPool = oRetained;
		matePool = mRetained;
		Check(oRetained == 2m && oLoss == 8m && mRetained == 2m && mLoss == 8m, "both players settle 10 -> retain 2, lose 8");
		ownerPool = CalamityMageRune.PoolAfterSummon(ownerPool, 10m);
		matePool = CalamityMageRune.PoolAfterSummon(matePool, 3m);
		Check(ownerPool == 12m && matePool == 5m, "owner and teammate pools stay independent (12 vs 5)");
		(oRetained, oLoss) = CalamityMageRune.SettleTurnEndPool(ownerPool, CalamityMageRune.OstyHpLossPercent);
		(mRetained, mLoss) = CalamityMageRune.SettleTurnEndPool(matePool, CalamityMageRune.OstyHpLossPercent);
		Check(oRetained == 2m && oLoss == 10m && mRetained == 1m && mLoss == 4m, "turn 2: owner 12 -> lose 10, teammate 5 -> lose 4");
		(decimal Pool, decimal Summon, decimal Expected)[] afterCases = [(0m, 10m, 10m), (2m, 10m, 12m), (10m, 7.5m, 17m), (5m, 0m, 5m), (5m, -5m, 5m), (3m, 0.9m, 3m), (20m, 100m, 120m)];
		foreach ((decimal pool, decimal summon, decimal expected) in afterCases)
		{
			decimal actual = CalamityMageRune.PoolAfterSummon(pool, summon);
			Check(actual == expected, $"PoolAfterSummon({pool},{summon}) expected {expected}, got {actual}");
		}

		// 3) 回合结束：正常回合全体玩家各自结算；额外回合只结算实际结束额外回合者；顺序 owner 优先、其余按 NetId。
		Check(source.Contains("IReadOnlyList<Player> extraTurnPlayers = CombatManager.Instance.PlayersTakingExtraTurn;", StringComparison.Ordinal) && source.Contains("IEnumerable<Player> endingPlayers = extraTurnPlayers.Count > 0 ? extraTurnPlayers : combatState.Players;", StringComparison.Ordinal), "turn end covers all ending players: normal turn = all players, extra turn = PlayersTakingExtraTurn");
		Check(source.Contains("foreach (Player player in endingPlayers.OrderBy(player => player == Owner ? 0 : 1).ThenBy(static player => player.NetId).ToList())", StringComparison.Ordinal) && source.Contains("await SettlePlayerTurnEndAsync(choiceContext, player);", StringComparison.Ordinal), "each ending player is settled deterministically (owner first, then NetId)");
		int settleMethod = source.IndexOf("private async Task SettlePlayerTurnEndAsync(PlayerChoiceContext choiceContext, Player player)", StringComparison.Ordinal);
		int ownPool = source.IndexOf("_summonHpPools.TryGetValue(player.NetId, out decimal previousPool)", StringComparison.Ordinal);
		int ownDead = source.IndexOf("if (player.Creature.IsDead)", StringComparison.Ordinal);
		int ownOsty = source.IndexOf("if (player.Osty is not { IsAlive: true } osty)", StringComparison.Ordinal);
		int ownSettle = source.IndexOf("SettleTurnEndPool(previousPool, DynamicVars[\"OstyHpLossPercent\"].BaseValue)", StringComparison.Ordinal);
		int ownAssign = source.IndexOf("_summonHpPools[player.NetId] = retained;", StringComparison.Ordinal);
		int ownDamage = source.IndexOf("await CreatureCmd.Damage(choiceContext, osty, hpLoss, ValueProp.Unblockable | ValueProp.Unpowered, null, null);", StringComparison.Ordinal);
		Check(settleMethod >= 0 && ownPool > settleMethod && ownDead > ownPool && ownOsty > ownDead && ownSettle > ownOsty && ownAssign > ownSettle && ownDamage > ownAssign, "each player: own pool -> own death/Osty checks -> settle -> retain -> damage own Osty");
		Check(!source.Contains("Owner.Osty is not", StringComparison.Ordinal) && !source.Contains("Owner.Osty is {", StringComparison.Ordinal) && !source.Contains("Owner.Osty is not { IsAlive: true }", StringComparison.Ordinal), "turn-end no longer special-cases owner Osty only");
		Check(source.Contains("PackLog.Info(LogTag, $\"Turn-end settlement: player={player.NetId} pool {previousPool}", StringComparison.Ordinal), "settlement log identifies player and pool/HP before-after");
		Check(source.Contains("public override Task BeforeCombatStart()", StringComparison.Ordinal) && source.Contains("ResetAllPools(\"combat start\")", StringComparison.Ordinal), "all pools reset at combat start");

		// 4) 重置：本人/其奥斯提死亡清对应池；持有者死亡清空全部池；免死不清。
		Check(source.Contains("if (wasRemovalPrevented)", StringComparison.Ordinal) && source.Contains("if (target == Owner.Creature)", StringComparison.Ordinal) && source.Contains("ResetAllPools(\"owner died\")", StringComparison.Ordinal), "owner actual death clears all pools; prevented death skipped");
		Check(source.Contains("if (target.Monster is Osty && target.PetOwner is { } petOwner)", StringComparison.Ordinal) && source.Contains("ResetPlayerPool(petOwner, \"Osty died\")", StringComparison.Ordinal), "dead Osty clears only its owner's pool");
		Check(source.Contains("if (target.Player is { } deadPlayer)", StringComparison.Ordinal) && source.Contains("ResetPlayerPool(deadPlayer, \"player died\")", StringComparison.Ordinal), "dead player clears that player's pool");
		Check(source.Contains("ResetPlayerPool(player, \"Osty not alive at turn end\")", StringComparison.Ordinal) && source.Contains("ResetPlayerPool(player, \"player dead at turn end\")", StringComparison.Ordinal) && source.Contains("ResetAllPools(\"owner dead at turn end\")", StringComparison.Ordinal), "turn-end clears dead player/no-Osty pools and all pools when owner dead");
		Check(source.Contains("private void ResetPlayerPool(Player player, string reason)", StringComparison.Ordinal) && source.Contains("private void ResetAllPools(string reason)", StringComparison.Ordinal), "per-player and all-pool reset helpers present");

		// 5) 11 语：新文案明确「所有玩家/各自」，仍为 80%/20% 且无旧 70%。
		Dictionary<string, string> markers = new()
		{
			["ara"] = "الخاص بكل لاعب",
			["eng"] = "each player's [gold]Osty[/gold]",
			["esp"] = "de cada jugador",
			["fra"] = "de chaque joueur",
			["jpn"] = "各プレイヤーの[gold]オスティ[/gold]",
			["kor"] = "각 플레이어의 [gold]골골이[/gold]",
			["ptb"] = "de cada jogador",
			["rus"] = "каждого игрока",
			["spa"] = "de cada jugador",
			["tha"] = "ของผู้เล่นแต่ละคน",
			["zhs"] = "所有玩家的[gold]奥斯提[/gold]各自失去",
		};
		foreach ((string language, string marker) in markers)
		{
			string path = Path.Combine(root, "assets", "localization", language, "relics.json");
			using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
			string text = document.RootElement.GetProperty("CALAMITY_MAGE_RUNE.description").GetString() ?? "";
			Check(text.Contains("[blue]80%[/blue]", StringComparison.Ordinal) && text.Contains("[blue]20%[/blue]", StringComparison.Ordinal) && !text.Contains("70%", StringComparison.Ordinal) && text.Contains(marker, StringComparison.Ordinal), $"Calamity Mage localization {language} says each player's Osty with 80%/20%", text);
		}
		string zhs = Read(Path.Combine("assets", "localization", "zhs", "relics.json"));
		Check(zhs.Contains("所有玩家的[gold]奥斯提[/gold]各自失去通过该海克斯获得的[gold]召唤[/gold]值[blue]80%[/blue]的生命", StringComparison.Ordinal) && zhs.Contains("每次结算后各自的召唤值剩余[blue]20%[/blue]", StringComparison.Ordinal), "zhs says every player's Osty loses 80% of its own gained summon and retains 20%");
		Check(!zhs.Contains("[gold]奥斯提[/gold]失去通过该海克斯获得的[gold]召唤[/gold]值[blue]80%[/blue]的生命", StringComparison.Ordinal), "zhs old singular-Osty wording removed");
		Check(Read(Path.Combine("assets", "localization", "eng", "relics.json")).Contains("after each settlement, that player's value retains [blue]20%[/blue] (rounded down)", StringComparison.Ordinal), "eng says each player's value retains 20% after settlement");

		foreach (string error in errors)
		{
			yield return error;
		}
	}
}
