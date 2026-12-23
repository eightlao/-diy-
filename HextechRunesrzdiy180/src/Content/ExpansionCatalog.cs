using HextechRunes;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.RelicPools;

namespace HextechRunesrzdiy180;

/// <summary>
/// HextechRunesrzdiy180 注册清单（格式对齐 HextechRunesSponsorPack/Content/SponsorCatalog.cs）：
/// 玩家海克斯/敌方海克斯只经 HextechRunesApi 公开入口注册；敌方效果的活动态检测用反射读 HextechMayhemModifier。
/// 31 海克斯版：28 个玩家海克斯（含永恒之火）+ 3 个敌方海克斯，全部经公开 API 注册。
/// </summary>
internal static class ExpansionCatalog
{
	private const string LogTag = "Registration";
	private const string PoolLabelKey = "SPONSOR_PACK";
	private const string ConfigSectionTitleKey = "HEXTECH_CONFIG_SOURCE_EXTRA_PACK";

	private static readonly (Type Rune, HextechRarityTier Rarity, PlayerRuneCharacterPool? Pool, int Order, string Tag)[] PlayerRunes =
	[
		(typeof(EternalFlameRune), HextechRarityTier.Prismatic, PlayerRuneCharacterPool.Ironclad, 39, "STATUS"),
		(typeof(ExplorerRune), HextechRarityTier.Silver, null, 0, "COMPREHENSIVE"),
		(typeof(RapidHuntRune), HextechRarityTier.Gold, null, 0, "OUTPUT"),
		(typeof(RareTreasureRune), HextechRarityTier.Prismatic, null, 0, "ECONOMY"),
		(typeof(InfectedPrismRune), HextechRarityTier.Gold, null, 0, "MULTIPLAYER"),
		(typeof(BottledStormRune), HextechRarityTier.Gold, null, 0, "RESOURCE"),
		(typeof(LimitBreakRune), HextechRarityTier.Prismatic, PlayerRuneCharacterPool.Ironclad, 40, "OUTPUT"),
		(typeof(RainbowReleaseRune), HextechRarityTier.Gold, PlayerRuneCharacterPool.Defect, 40, "ORB"),
		(typeof(NinjutsuTrainingRune), HextechRarityTier.Gold, PlayerRuneCharacterPool.Silent, 34, "SHIV"),
		(typeof(TrueNineDragonPowerRune), HextechRarityTier.Gold, null, 0, "STACKING"),
		(typeof(ImbuedTrioRune), HextechRarityTier.Prismatic, null, 0, "COMPREHENSIVE"),
		(typeof(HarmonicResonanceRune), HextechRarityTier.Silver, null, 0, "MULTIPLAYER"),
		(typeof(DivineResonanceRune), HextechRarityTier.Gold, null, 0, "MULTIPLAYER"),
		(typeof(EternalEchoRune), HextechRarityTier.Prismatic, null, 0, "MULTIPLAYER"),
		(typeof(SacredBarkRune), HextechRarityTier.Silver, null, 0, "RESOURCE"),
		(typeof(DeathReaperRune), HextechRarityTier.Silver, PlayerRuneCharacterPool.Ironclad, 41, "OUTPUT"),
		(typeof(ChosenCheeseRune), HextechRarityTier.Gold, null, 0, "SURVIVAL"),
		(typeof(CalamityMageRune), HextechRarityTier.Prismatic, PlayerRuneCharacterPool.Necrobinder, 39, "SUMMON"),
		(typeof(ExperimentSubjectRune), HextechRarityTier.Prismatic, null, 0, "STACKING"),
		(typeof(MillenniumNecklaceRune), HextechRarityTier.Silver, null, 0, "RESOURCE"),
		(typeof(MillenniumEyeRune), HextechRarityTier.Silver, null, 0, "RESOURCE"),
		(typeof(MillenniumStaffRune), HextechRarityTier.Silver, null, 0, "SURVIVAL"),
		(typeof(GoldRichesRune), HextechRarityTier.Gold, null, 0, "ECONOMY"),
		(typeof(VakuuContractRune), HextechRarityTier.Prismatic, null, 0, "RANDOM"),
		(typeof(BombardierRune), HextechRarityTier.Gold, null, 0, "OUTPUT"),
		(typeof(ThrashUpgradeRune), HextechRarityTier.Prismatic, PlayerRuneCharacterPool.Ironclad, 42, "OUTPUT"),
		(typeof(ClearConscienceRune), HextechRarityTier.Silver, null, 0, "STATUS"),
		(typeof(ChampionBeltRune), HextechRarityTier.Silver, null, 0, "COMPREHENSIVE")
	];

	private static readonly Type[] CustomCardTypes =
	[
		typeof(QunbolongCard), typeof(QunbolongAcetateCard), typeof(MetenoloneCard), typeof(StanozololCard),
		typeof(TrestoloneCard), typeof(OralMetenoloneCard), typeof(OxandroloneCard), typeof(OxymetholoneCard),
		typeof(WinstrolCard), typeof(DeathReaperCard),
		typeof(RzdiyConsumeCard), typeof(RzdiyNecronomicurseCard), typeof(RzdiyLessonLearnedCard),
		typeof(DeusExMachinaCard), typeof(MiracleCard), typeof(RzdiyHex085Card),
		typeof(RzdiyHex129Card), typeof(RzdiyHex135Card)
	];

	internal static int RegisterAll()
	{
		int failures = 0;
		// 自定义卡（9 张兽药 + 死亡收割）走游戏公开 ModHelper 加入 TokenCardPool；
		// 4 个 TemporaryStrengthPower 子类由游戏按程序集发现，无需入池。
		foreach (Type cardType in CustomCardTypes)
		{
			try { ModHelper.AddModelToPool(typeof(TokenCardPool), cardType); }
			catch (Exception ex) { failures++; PackLog.Warn(LogTag, $"Failed to add custom card {cardType.Name} to TokenCardPool: {ex.GetType().Name}: {ex.Message}"); }
		}

		try { ModHelper.AddModelToPool(typeof(SharedRelicPool), typeof(RzdiyDamaruRelic)); }
		catch (Exception ex) { failures++; PackLog.Warn(LogTag, $"Failed to add RzdiyDamaruRelic to SharedRelicPool: {ex.GetType().Name}: {ex.Message}"); }

		// 3 个敌方海克斯：展示遗物复用同名玩家海克斯，效果在 EnemyHexes/ExternalEnemyHexes.cs。
		try { HextechRunesApi.RegisterEnemyHex(typeof(RareTreasureRune), typeof(RareTreasureEnemyPower), HextechRarityTier.Prismatic, 1, 1, 1, assetModId: ModInfo.Id); }
		catch (Exception ex) { failures++; PackLog.Warn(LogTag, $"Failed to register enemy hex RareTreasure: {ex.GetType().Name}: {ex.Message}"); }
		try { HextechRunesApi.RegisterEnemyHex(typeof(GoldRichesRune), typeof(GoldRichesEnemyPower), HextechRarityTier.Gold, 25, 40, 60, assetModId: ModInfo.Id); }
		catch (Exception ex) { failures++; PackLog.Warn(LogTag, $"Failed to register enemy hex GoldRiches: {ex.GetType().Name}: {ex.Message}"); }
		try { HextechRunesApi.RegisterEnemyHex(typeof(BombardierRune), typeof(BombardierEnemyPower), HextechRarityTier.Gold, 50, 25, 15, assetModId: ModInfo.Id); }
		catch (Exception ex) { failures++; PackLog.Warn(LogTag, $"Failed to register enemy hex Bombardier: {ex.GetType().Name}: {ex.Message}"); }
				// round145: 28 条玩家海克斯也走整批校验快通道（否则 Android 上每条都要全量枚举 AbstractModel）。
		int? expansionFast = RzdiyBatchFastRegistration.TryRegisterExpansion(PlayerRunes);
		if (expansionFast is int expansionFastFailures)
		{
			failures += expansionFastFailures;
		}
		else
		{
	foreach ((Type rune, HextechRarityTier rarity, PlayerRuneCharacterPool? pool, int order, string tag) in PlayerRunes)
			{
				try
				{
					HextechRunesApi.RegisterPlayerRune(rune, rarity, characterPool: pool, characterOrder: order, tagKey: tag, assetModId: ModInfo.Id);
					PackLog.Info(LogTag, $"Registered player rune {rune.Name} ({rarity}).");
				}
				catch (Exception ex)
				{
					failures++;
					PackLog.Warn(LogTag, $"Failed to register player rune {rune.Name}: {ex.GetType().Name}: {ex.Message}");
				}
			}
		}

		// 2026-12-21 round109 重修：角色专属（7 条）不设外部池标签，让官方 GetPlayerRunePoolKey 回落到
		// CharacterRunePools → 各自角色分类筛选；该角色分类内按 sourceKey 自动分「本体 / 额外拓展包」两组。
		// 通用/多角色仍用 SPONSOR_PACK「拓展包」筛选。
		foreach ((Type rune, _, PlayerRuneCharacterPool? pool, _, _) in PlayerRunes)
		{
			if (pool.HasValue) continue;
			try { HextechRunesInterop.SetPlayerRunePoolLabel(rune, PoolLabelKey); }
			catch (Exception ex) { PackLog.Warn(LogTag, $"Failed to set pool label for {rune.Name}: {ex.GetType().Name}: {ex.Message}"); }
		}
		try { HextechRunesInterop.RegisterConfigSectionTitle(ModInfo.Id, ConfigSectionTitleKey); }
		catch (Exception ex) { PackLog.Warn(LogTag, $"Failed to register config section title: {ex.GetType().Name}: {ex.Message}"); }

		PackLog.Info(LogTag, $"Registered 31-hex expansion content: {PlayerRunes.Length} player runes; {failures} failure(s).");
		return failures;
	}
}
