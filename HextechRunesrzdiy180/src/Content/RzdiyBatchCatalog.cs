using HextechRunes;
using System.Collections.Generic;

namespace HextechRunesrzdiy180;

/// <summary>149 条新海克斯批次：本轮接入 136 条玩家条目（13 条敌方条目待敌方海克斯机制登记）。</summary>
internal static partial class RzdiyBatchCatalog
{
	private const string LogTag = "Registration";
	private const string PoolLabelKey = "SPONSOR_PACK";

	private static readonly (Type Rune, HextechRarityTier Rarity)[] Entries =
	[

		(typeof(RzdiyHex001Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex002Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex003Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex004Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex005Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex006Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex007Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex008Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex009Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex010Rune), HextechRarityTier.Prismatic),
		(typeof(RzdiyHex011Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex012Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex013Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex014Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex015Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex016Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex017Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex018Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex019Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex020Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex021Rune), HextechRarityTier.Prismatic),
		(typeof(RzdiyHex022Rune), HextechRarityTier.Prismatic),
		(typeof(RzdiyHex023Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex024Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex025Rune), HextechRarityTier.Prismatic),
		(typeof(RzdiyHex026Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex027Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex028Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex029Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex030Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex031Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex032Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex033Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex034Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex035Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex037Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex038Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex039Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex040Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex041Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex043Rune), HextechRarityTier.Prismatic),
		(typeof(RzdiyHex045Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex046Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex047Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex049Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex050Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex051Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex052Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex053Rune), HextechRarityTier.Prismatic),
		(typeof(RzdiyHex054Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex055Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex056Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex057Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex058Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex059Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex060Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex061Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex062Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex063Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex064Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex065Rune), HextechRarityTier.Prismatic),
		(typeof(RzdiyHex066Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex067Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex068Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex069Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex070Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex071Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex072Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex073Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex074Rune), HextechRarityTier.Prismatic),
		(typeof(RzdiyHex075Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex076Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex077Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex078Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex079Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex080Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex081Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex082Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex083Rune), HextechRarityTier.Prismatic),
		(typeof(RzdiyHex084Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex085Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex086Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex087Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex088Rune), HextechRarityTier.Prismatic),
		(typeof(RzdiyHex089Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex090Rune), HextechRarityTier.Prismatic),
		(typeof(RzdiyHex091Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex092Rune), HextechRarityTier.Prismatic),
		(typeof(RzdiyHex093Rune), HextechRarityTier.Prismatic),
		(typeof(RzdiyHex094Rune), HextechRarityTier.Prismatic),
		(typeof(RzdiyHex096Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex097Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex098Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex099Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex100Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex101Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex102Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex103Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex104Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex105Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex106Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex107Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex108Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex109Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex110Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex111Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex112Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex113Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex114Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex115Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex116Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex117Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex118Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex119Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex122Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex123Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex127Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex129Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex130Rune), HextechRarityTier.Prismatic),
		(typeof(RzdiyHex131Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex132Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex133Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex134Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex135Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex136Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex137Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex138Rune), HextechRarityTier.Prismatic),
		(typeof(RzdiyHex139Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex141Rune), HextechRarityTier.Silver),
		(typeof(RzdiyHex142Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex143Rune), HextechRarityTier.Prismatic),
		(typeof(RzdiyHex144Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex145Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex147Rune), HextechRarityTier.Gold),
		(typeof(RzdiyHex148Rune), HextechRarityTier.Prismatic),
		(typeof(RzdiyHex149Rune), HextechRarityTier.Prismatic),
	];

	private static readonly IReadOnlyDictionary<Type, PlayerRuneCharacterPool> CharacterPools =
		new Dictionary<Type, PlayerRuneCharacterPool>
		{
			[typeof(RzdiyHex001Rune)] = PlayerRuneCharacterPool.Defect,
			[typeof(RzdiyHex002Rune)] = PlayerRuneCharacterPool.Ironclad,
			[typeof(RzdiyHex003Rune)] = PlayerRuneCharacterPool.Silent,
			[typeof(RzdiyHex004Rune)] = PlayerRuneCharacterPool.Defect,
			[typeof(RzdiyHex005Rune)] = PlayerRuneCharacterPool.Regent,
			[typeof(RzdiyHex006Rune)] = PlayerRuneCharacterPool.Necrobinder,
			[typeof(RzdiyHex007Rune)] = PlayerRuneCharacterPool.Ironclad,
			[typeof(RzdiyHex013Rune)] = PlayerRuneCharacterPool.Silent,
			[typeof(RzdiyHex014Rune)] = PlayerRuneCharacterPool.Ironclad,
			[typeof(RzdiyHex015Rune)] = PlayerRuneCharacterPool.Regent,
			[typeof(RzdiyHex016Rune)] = PlayerRuneCharacterPool.Regent,
			[typeof(RzdiyHex021Rune)] = PlayerRuneCharacterPool.Regent,
			[typeof(RzdiyHex022Rune)] = PlayerRuneCharacterPool.Ironclad,
			[typeof(RzdiyHex029Rune)] = PlayerRuneCharacterPool.Regent,
			[typeof(RzdiyHex031Rune)] = PlayerRuneCharacterPool.Defect,
			[typeof(RzdiyHex035Rune)] = PlayerRuneCharacterPool.Defect,
			[typeof(RzdiyHex041Rune)] = PlayerRuneCharacterPool.Silent,
			[typeof(RzdiyHex049Rune)] = PlayerRuneCharacterPool.Defect,
			[typeof(RzdiyHex050Rune)] = PlayerRuneCharacterPool.Defect,
			[typeof(RzdiyHex059Rune)] = PlayerRuneCharacterPool.Defect,
			[typeof(RzdiyHex060Rune)] = PlayerRuneCharacterPool.Defect,
			[typeof(RzdiyHex061Rune)] = PlayerRuneCharacterPool.Defect,
			[typeof(RzdiyHex065Rune)] = PlayerRuneCharacterPool.Silent,
			[typeof(RzdiyHex067Rune)] = PlayerRuneCharacterPool.Ironclad,
			[typeof(RzdiyHex084Rune)] = PlayerRuneCharacterPool.Regent,
			[typeof(RzdiyHex086Rune)] = PlayerRuneCharacterPool.Necrobinder,
			[typeof(RzdiyHex088Rune)] = PlayerRuneCharacterPool.Necrobinder,
			[typeof(RzdiyHex090Rune)] = PlayerRuneCharacterPool.Defect,
			[typeof(RzdiyHex097Rune)] = PlayerRuneCharacterPool.Necrobinder,
			[typeof(RzdiyHex098Rune)] = PlayerRuneCharacterPool.Silent,
			[typeof(RzdiyHex102Rune)] = PlayerRuneCharacterPool.Defect,
			[typeof(RzdiyHex103Rune)] = PlayerRuneCharacterPool.Regent,
			[typeof(RzdiyHex104Rune)] = PlayerRuneCharacterPool.Necrobinder,
			[typeof(RzdiyHex106Rune)] = PlayerRuneCharacterPool.Silent,
			[typeof(RzdiyHex107Rune)] = PlayerRuneCharacterPool.Ironclad,
			[typeof(RzdiyHex129Rune)] = PlayerRuneCharacterPool.Defect,
			[typeof(RzdiyHex130Rune)] = PlayerRuneCharacterPool.Necrobinder,
			[typeof(RzdiyHex131Rune)] = PlayerRuneCharacterPool.Silent,
			[typeof(RzdiyHex132Rune)] = PlayerRuneCharacterPool.Necrobinder,
			[typeof(RzdiyHex134Rune)] = PlayerRuneCharacterPool.Silent,
			[typeof(RzdiyHex136Rune)] = PlayerRuneCharacterPool.Ironclad,
			[typeof(RzdiyHex137Rune)] = PlayerRuneCharacterPool.Ironclad,
			[typeof(RzdiyHex138Rune)] = PlayerRuneCharacterPool.Ironclad,
			[typeof(RzdiyHex141Rune)] = PlayerRuneCharacterPool.Silent,
			[typeof(RzdiyHex142Rune)] = PlayerRuneCharacterPool.Silent,
			[typeof(RzdiyHex143Rune)] = PlayerRuneCharacterPool.Silent,
			[typeof(RzdiyHex149Rune)] = PlayerRuneCharacterPool.Fool,
		};

	internal static PlayerRuneCharacterPool? GetCharacterPool(Type runeType)
		=> CharacterPools.TryGetValue(runeType, out PlayerRuneCharacterPool pool) ? pool : null;

	internal static int RegisterAll()
	{
		// round145: 136 条逐条走 public API 会重复全量扫描 AbstractModel 约 136 次（PC 实测 3.8 秒，Android 启动卡死）。
		// 先把整批 ModelId 唯一性校验一次，再走同一内部登记入口；快通道不可用则回退原逐条路径。
		if (RzdiyBatchFastRegistration.TryRegisterAll(Entries, CharacterPools) is int fastFailures)
		{
			return fastFailures;
		}
		PackLog.Info(LogTag, "Batch registration fast path unavailable; falling back to per-rune HextechRunesApi registration.");

		int failures = 0;
		foreach ((Type rune, HextechRarityTier rarity) in Entries)
		{
			try
			{
				PlayerRuneCharacterPool? characterPool = CharacterPools.TryGetValue(rune, out PlayerRuneCharacterPool pool)
					? pool
					: null;
				// 幸运方块与面包三明治同式：仅由三件「古怪的」海克斯合成，常态不进选择池。
				PlayerRuneFlags flags = rune == typeof(RzdiyHex040Rune) ? PlayerRuneFlags.SelectionExcluded : PlayerRuneFlags.None;
				HextechRunesApi.RegisterPlayerRune(rune, rarity, flags: flags, characterPool: characterPool, tagKey: "COMPREHENSIVE", assetModId: ModInfo.Id);
				// 2026-12-21 round109 重修：角色专属 47 条不设外部池标签 → 官方 GetPlayerRunePoolKey 回落到
				// CharacterRunePools → 各自角色分类筛选，角色分类内按 sourceKey 分「本体 / 额外拓展包」。
				// 通用/多角色/联机仍用 SPONSOR_PACK「拓展包」筛选。
				if (!characterPool.HasValue) { try { HextechRunesInterop.SetPlayerRunePoolLabel(rune, PoolLabelKey); } catch { } }
			}
			catch (Exception ex)
			{
				failures++;
				PackLog.Warn(LogTag, $"Failed to register batch rune {rune.Name}: {ex.GetType().Name}: {ex.Message}");
			}
		}
		PackLog.Info(LogTag, $"Registered {Entries.Length} new batch player runes; {failures} failure(s); characterPool classified {CharacterPools.Count}; character-specific runes use their character-pool filters.");
		return failures;
	}
}
