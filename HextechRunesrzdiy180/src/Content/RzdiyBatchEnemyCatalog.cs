namespace HextechRunesrzdiy180;

// ============================================================================
// 注册入口：lead 在 ModEntry.RegisterAll 里加一行
//     failures += RzdiyBatchEnemyCatalog.RegisterAll();
// 即可（需在 HextechRunesApi.ApiVersion >= 3 的检查之后、Harmony 补丁枚举之前）。
// ============================================================================

internal static class RzdiyBatchEnemyCatalog
{
	private const string LogTag = "Registration";

	private static bool IsMultiplayerState(IRunState state)
	{
		return state.Players.Count > 1;
	}

	private static bool IsNotFirstAct(IRunState state)
	{
		return state.CurrentActIndex > 0;
	}

	// 2026-12-21 round110：所有玩家角色都是故障机器人时，敌方认知偏差 036 不出现（isAvailable 条件）。
	private static bool IsNotAllDefectPlayers(IRunState state)
	{
		return !state.Players.All(static player => player.Character.Id == ModelDb.GetId<MegaCrit.Sts2.Core.Models.Characters.Defect>());
	}

	private static bool Is036Available(IRunState state)
	{
		return IsNotFirstAct(state) && IsNotAllDefectPlayers(state);
	}

	internal static int RegisterAll()
	{
		int failures = 0;
		// 036 认知偏差（金，一层不出现，且所有玩家角色都是故障机器人时不出现）：上 1/2/3 张获得的牌 → 固有认知偏差。
		TryRegister(ref failures, typeof(RzdiyHex035Rune), typeof(RzdiyHex036EnemyPower), HextechRarityTier.Gold, 1, 2, 3, Is036Available);
		// 042 弱击（银）：敌人给予的虚弱翻倍。
		TryRegister(ref failures, typeof(RzdiyHex041Rune), typeof(RzdiyHex042EnemyPower), HextechRarityTier.Silver, 1, 1, 1);
		// 044 超前消费（彩）：前 2/3/4 个属性锻造器费用翻倍。
		TryRegister(ref failures, typeof(RzdiyHex043Rune), typeof(RzdiyHex044EnemyPower), HextechRarityTier.Prismatic, 2, 3, 4);
		// 048 谁选的硫磺！（金，联机敌方）：回合开始全体敌人 +2 力量，每个因此获得力量的友方使全体再得 0/1/1。
		// amount 编码 1/2/2（Amount - 1 = 0/1/1；0 层档位不会施加 Power）。
		TryRegister(ref failures, typeof(RzdiyHex047Rune), typeof(RzdiyHex048EnemyPower), HextechRarityTier.Gold, 1, 2, 2, IsMultiplayerState);
		// 095 安东尼的怨恨（金）：你删牌会失去 4/8/12 生命。
		TryRegister(ref failures, typeof(RzdiyHex096Rune), typeof(RzdiyHex095EnemyPower), HextechRarityTier.Gold, 4, 8, 12);
		// 120 孤注一掷（金）：回合开始 +25/45/120 格挡，并获得「孤注一掷」。
		TryRegister(ref failures, typeof(RzdiyHex119Rune), typeof(RzdiyHex120EnemyPower), HextechRarityTier.Gold, 25, 45, 120);
		// 121 自动防御（银）：回合结束时若无格挡，获得 5/10/15 格挡。
		TryRegister(ref failures, typeof(RzdiyHex110Rune), typeof(RzdiyHex121EnemyPower), HextechRarityTier.Silver, 5, 10, 15);
		// 124 祸不单行（彩）：生成/获得/抽到状态牌时，随机生成 1/1/2 张状态牌到弃牌堆。
		TryRegister(ref failures, typeof(RzdiyHex124EnemyRune), typeof(RzdiyHex124EnemyPower), HextechRarityTier.Prismatic, 1, 1, 2);
		// 125 痛苦永存（彩）：诅咒和状态牌无法消耗（回手），诅咒牌获得永恒。
		TryRegister(ref failures, typeof(RzdiyHex125EnemyRune), typeof(RzdiyHex125EnemyPower), HextechRarityTier.Prismatic, 1, 1, 1);
		// 126 黑蜡烛（银）：所有诅咒获得永恒。
		TryRegister(ref failures, typeof(RzdiyHex126EnemyRune), typeof(RzdiyHex126EnemyPower), HextechRarityTier.Silver, 1, 1, 1);
		// 128 撵轧（金）：所有敌人获得 50 层残酷（敌方残酷：对易伤目标的攻击伤害 +50%，见 128 补丁）。
		TryRegister(ref failures, typeof(RzdiyHex127Rune), typeof(RzdiyHex128EnemyPower), HextechRarityTier.Gold, 50, 50, 50);
		// 140 强力护盾（彩）：回合结束时若护甲 >= 16，改为 15。
		TryRegister(ref failures, typeof(RzdiyHex140Rune), typeof(RzdiyHex140EnemyPower), HextechRarityTier.Prismatic, 1, 1, 1);
		// 146 能量汲取（金）：敌方造成未被格挡伤害时，下回合玩家能量 -1，每回合至多 2 次（Amount=2 即上限）。
		TryRegister(ref failures, typeof(RzdiyHex145Rune), typeof(RzdiyHex146EnemyPower), HextechRarityTier.Gold, 2, 2, 2);

		PackLog.Info(LogTag, $"Registered 13 RzdiyBatch enemy hexes; {failures} failure(s).");
		return failures;
	}

	private static void TryRegister(
		ref int failures,
		Type displayRelicType,
		Type powerType,
		HextechRarityTier rarity,
		int amountAct1,
		int amountAct2,
		int amountAct3,
		Func<IRunState, bool>? isAvailable = null)
	{
		try
		{
			HextechRunesApi.RegisterEnemyHex(
				displayRelicType,
				powerType,
				rarity,
				amountAct1,
				amountAct2,
				amountAct3,
				assetModId: ModInfo.Id,
				isAvailable: isAvailable);
			PackLog.Info(LogTag, $"Registered RzdiyBatch enemy hex {displayRelicType.Name} -> {powerType.Name} ({rarity}, {amountAct1}/{amountAct2}/{amountAct3}).");
		}
		catch (Exception ex)
		{
			failures++;
			PackLog.Warn(LogTag, $"Failed to register RzdiyBatch enemy hex {displayRelicType.Name}: {ex.GetType().Name}: {ex.Message}");
		}
	}
}
