using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.RelicPools;

namespace HextechRunesrzdiy220;

/// <summary>本包全部内容的登记入口。表在 <c>PackCatalog.PlayerHexes.cs</c> 与 <c>PackCatalog.EnemyHexes.cs</c>。</summary>
/// <remarks>单条登记失败只影响该条目，其余继续；返回值是失败条数。</remarks>
internal static partial class PackCatalog
{
	internal const string PoolLabelKey = "SPONSOR_PACK";

	private const string LogTag = "Registration";
	private const string ConfigSectionTitleKey = "HEXTECH_CONFIG_SOURCE_EXTRA_PACK";

	private static readonly Type[] TokenCards =
	[
		typeof(QunbolongCard),
		typeof(QunbolongAcetateCard),
		typeof(MetenoloneCard),
		typeof(StanozololCard),
		typeof(TrestoloneCard),
		typeof(OralMetenoloneCard),
		typeof(OxandroloneCard),
		typeof(OxymetholoneCard),
		typeof(WinstrolCard),
		typeof(DeathReaperCard),
		typeof(RzdiyConsumeCard),
		typeof(RzdiyNecronomicurseCard),
		typeof(RzdiyLessonLearnedCard),
		typeof(DeusExMachinaCard),
		typeof(MiracleCard),
		typeof(RzdiyHex085Card),
		typeof(RzdiyHex129Card),
		typeof(RzdiyHex135Card),
		typeof(RzdiyAcupointCard),
		typeof(RzdiyGhostlyArmorCard),
		typeof(RzdiyRecursionCard),
		typeof(RzdiyFissionCard),
		typeof(RzdiyImmolateCard),
		typeof(RzdiyPhantomKillerCard),
		typeof(RzdiySeekCard),
		typeof(RzdiyInsightCard)
	];

	internal static int RegisterAll()
	{
		int failures = 0;
		foreach (Type card in TokenCards)
		{
			failures += TryRegister(card, static type => ModHelper.AddModelToPool(typeof(TokenCardPool), type));
		}

		failures += TryRegister(typeof(RzdiyDamaruRelic), static type => ModHelper.AddModelToPool(typeof(SharedRelicPool), type));
		failures += RegisterPlayerHexes();
		failures += RegisterEnemyHexes();
		failures += TryRegister(typeof(PackCatalog), static _ => HextechRunesInterop.RegisterConfigSectionTitle(ModInfo.Id, ConfigSectionTitleKey));

		PackLog.Info(LogTag, $"Registered {PlayerHexes.Length} player hexes, {EnemyHexes.Length} enemy hexes and {TokenCards.Length} cards; {failures} failure(s).");
		return failures;
	}

	/// <summary>登记时声明的角色池；通用海克斯返回 null。</summary>
	internal static PlayerRuneCharacterPool? GetCharacterPool(Type hexType) => CharacterPools.GetValueOrDefault(hexType);

	/// <summary>玩家角色对应的角色池；其他模组的角色返回 null。</summary>
	internal static PlayerRuneCharacterPool? GetCharacterPool(Player player)
	{
		return player.Character switch
		{
			Ironclad => PlayerRuneCharacterPool.Ironclad,
			Silent => PlayerRuneCharacterPool.Silent,
			Regent => PlayerRuneCharacterPool.Regent,
			Defect => PlayerRuneCharacterPool.Defect,
			Necrobinder => PlayerRuneCharacterPool.Necrobinder,
			Fool => PlayerRuneCharacterPool.Fool,
			_ => null
		};
	}

	private static int RegisterPlayerHexes()
	{
		int failures = PlayerHexBatchRegistration.TryRegister(PlayerHexes) ?? RegisterPlayerHexesOneByOne();

		// 角色专属的不设来源标签，本体会按角色池归类；其余归到「拓展包」。
		foreach (PlayerRuneRegistration hex in PlayerHexes)
		{
			if (!hex.CharacterPool.HasValue)
			{
				failures += TryRegister(hex.Type, static type => HextechRunesInterop.SetPlayerRunePoolLabel(type, PoolLabelKey));
			}
		}

		return failures;
	}

	private static int RegisterPlayerHexesOneByOne()
	{
		PackLog.Warn(LogTag, "Batch registration is unavailable with this HextechRunes build; using the public API one by one (slow start-up on phones).");
		int failures = 0;
		foreach (PlayerRuneRegistration hex in PlayerHexes)
		{
			failures += TryRegister(hex.Type, type => HextechRunesApi.RegisterPlayerRune(
				type,
				hex.Rarity,
				hex.Flags,
				hex.CharacterPool,
				hex.CharacterOrder,
				hex.TagKey,
				ModInfo.Id));
		}

		return failures;
	}

	internal static int TryRegister(Type type, Action<Type> register)
	{
		try
		{
			register(type);
			return 0;
		}
		catch (Exception ex)
		{
			PackLog.Warn(LogTag, $"Failed to register {type.Name}: {ex.GetType().Name}: {ex.Message}");
			return 1;
		}
	}
}
