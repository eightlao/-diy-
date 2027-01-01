using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Potions;
using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunesrzdiy220;

/// <summary>一个流派的牌、遗物（含锻造器）、海克斯与对应药水。</summary>
/// <remarks>
/// 原版的牌和遗物没有流派标记，按描述里的关键词逐一列出。海克斯先看登记的流派标签，
/// <paramref name="Hexes"/> 只列没有用流派标签登记的本包海克斯。药水按各角色池里与流派主题对应的那一瓶配对。
/// </remarks>
internal sealed record RzdiyHex068Archetype(
	string HexTagKey,
	HashSet<Type> Cards,
	HashSet<Type> Relics,
	HashSet<Type> Hexes,
	HashSet<Type> Potions)
{
	internal bool Includes(CardModel card) => Cards.Contains(card.GetType());

	internal bool Includes(RelicModel relic)
	{
		return Relics.Contains(relic.GetType())
			|| Hexes.Contains(relic.GetType())
			|| HextechInternals.GetPlayerRuneTagKey?.Invoke(relic) == HexTagKey;
	}

	internal bool Includes(PotionModel potion) => Potions.Contains(potion.GetType());
}

/// <summary>「创造与匕首」（068）的统一规则：流派交换、权重翻倍、特殊金色刷新、尘封魔典排除与药水替换。</summary>
internal static class RzdiyHex068Rules
{
	internal static readonly RzdiyHex068Archetype Poison = new(
		"POISON",
		[
			typeof(Accelerant), typeof(BouncingFlask), typeof(BubbleBubble), typeof(CorrosiveWave), typeof(Concoct),
			typeof(DeadlyPoison), typeof(Envenom), typeof(Haze), typeof(Mirage), typeof(NoxiousFumes), typeof(Outbreak),
			typeof(PoisonedStab), typeof(Snakebite)
		],
		[typeof(SneckoSkull), typeof(TwistedFunnel), typeof(VenomForge), typeof(NoxiousFumesForge)],
		[typeof(RzdiyHex065Rune)],
		[typeof(PoisonPotion)]);

	// 描述提到辉星的牌，加上所有消耗辉星的牌。
	internal static readonly RzdiyHex068Archetype Starlight = new(
		"STARLIGHT",
		[
			typeof(BigBang), typeof(BlackHole), typeof(ChildOfTheStars), typeof(Convergence), typeof(CrescentSpear),
			typeof(Genesis), typeof(GatherLight), typeof(Glow), typeof(HiddenCache), typeof(KnockoutBlow), typeof(Radiate),
			typeof(RoyalGamble), typeof(ShiningStrike), typeof(SolarStrike), typeof(TheSealedThrone), typeof(Venerate),
			typeof(Alignment), typeof(AstralPulse), typeof(CloakOfStars), typeof(Comet), typeof(Constellation),
			typeof(DecisionsDecisions), typeof(Devastate), typeof(DyingStar), typeof(FallingStar), typeof(GammaBlast),
			typeof(GuidingStar), typeof(MeteorShower), typeof(NeutronAegis), typeof(ParticleWall), typeof(Quasar),
			typeof(Reflect), typeof(Resonance), typeof(SevenStars), typeof(Stardust), typeof(TheSmith)
		],
		[
			typeof(DivineDestiny), typeof(DivineRight), typeof(GalacticDust), typeof(LunarPastry), typeof(SilverStarsForge),
			typeof(StarsForge)
		],
		[],
		[typeof(StarPotion)]);

	internal static readonly RzdiyHex068Archetype Colorless = new(
		"COLORLESS",
		[
			typeof(BundleOfJoy), typeof(HeirloomHammer), typeof(Largesse), typeof(ManifestAuthority), typeof(Quasar),
			typeof(SpectrumShift)
		],
		[],
		[typeof(RzdiyHex005Rune), typeof(RzdiyHex066Rune), typeof(RzdiyHex087Rune)],
		[typeof(CosmicConcoction)]);

	internal static readonly RzdiyHex068Archetype Shiv = new(
		"SHIV",
		[
			typeof(Accuracy), typeof(BladeDance), typeof(BladeOfInk), typeof(BladeSymphony), typeof(CloakAndDagger),
			typeof(FanOfKnives), typeof(HiddenDaggers), typeof(InfiniteBlades), typeof(KnifeTrap), typeof(LeadingStrike),
			typeof(PhantomBlades), typeof(StormOfSteel), typeof(UpMySleeve)
		],
		[],
		[
			typeof(NinjutsuTrainingRune), typeof(RzdiyHex105Rune), typeof(RzdiyHex106Rune), typeof(RzdiyHex141Rune),
			typeof(RzdiyHex142Rune), typeof(RzdiyHex143Rune)
		],
		[typeof(CunningPotion)]);

	/// <summary>持有 068 的猎人/储君；其他角色或未持有时返回 null。</summary>
	internal static RzdiyHex068Exchange? TryGetExchange(Player player)
	{
		if (player.Character is not (Silent or Regent) || player.GetRelic<RzdiyHex068Rune>() == null)
		{
			return null;
		}

		return player.Character is Silent
			? new RzdiyHex068Exchange(Poison, Colorless)
			: new RzdiyHex068Exchange(Starlight, Shiv);
	}

	internal static bool IsActive(Player player) => TryGetExchange(player) != null;

	internal static (RzdiyHex068Archetype Removed, RzdiyHex068Archetype Gained) GetExchange(Player player)
	{
		RzdiyHex068Exchange exchange = TryGetExchange(player)
			?? throw new InvalidOperationException("RzdiyHex068Rules.GetExchange called for a player without the 068 exchange.");
		return (exchange.Removed, exchange.Gained);
	}

	/// <summary>储君持有 068 时，达弗的尘封魔典不应出现或获得（其先古牌池含被移除的辉星先古牌）。</summary>
	internal static bool BlocksDustyTome(Player player) => BlocksDustyTome(player.Character is Regent, player.GetRelic<RzdiyHex068Rune>() != null);

	internal static bool BlocksDustyTome(bool isRegent, bool hasRune) => isRegent && hasRune;

	/// <summary>卡牌权重倍率：新体系的罕见（Uncommon）与稀有（Rare）牌 ×2，其余 ×1。</summary>
	internal static int GetCardWeightMultiplier(Player player, CardModel card)
	{
		RzdiyHex068Exchange? exchange = TryGetExchange(player);
		return GetCardWeightMultiplier(exchange != null, exchange?.Gained.Includes(card) == true, card.Rarity);
	}

	internal static int GetCardWeightMultiplier(bool active, bool isGained, CardRarity rarity)
	{
		return active && isGained && rarity is CardRarity.Uncommon or CardRarity.Rare ? 2 : 1;
	}

	/// <summary>海克斯（遗物）权重倍率：新体系海克斯 ×2。</summary>
	internal static int GetRuneWeightMultiplier(Player player, RelicModel relic)
	{
		RzdiyHex068Exchange? exchange = TryGetExchange(player);
		return GetRuneWeightMultiplier(exchange != null, exchange?.Gained.Includes(relic) == true);
	}

	internal static int GetRuneWeightMultiplier(bool active, bool isGained) => active && isGained ? 2 : 1;

	/// <summary>当前本局配置的有效金色刷新概率（0..100）。</summary>
	internal static int ClampGoldenRerollPercent(int goldenPercent) => Math.Clamp(goldenPercent, 0, 100);

	/// <summary>特殊金色刷新的新增概率：2×当前金色刷新概率，且与普通金色刷新合计不超过 100%。</summary>
	internal static int GetSpecialGoldenChancePercent(int goldenPercent)
	{
		int golden = ClampGoldenRerollPercent(goldenPercent);
		return Math.Min(checked(golden * 2), 100 - golden);
	}

	/// <summary>
	/// 普通金色刷新判定失败后才检测特殊金色刷新，因此条件概率为 S / (100 - G)；
	/// 用 [0, 100-G) 的稳定随机数 roll 与 S 比较即可得到无条件概率 S%。
	/// </summary>
	internal static bool ShouldActivateSpecialGoldenReroll(int goldenPercent, int roll)
	{
		int golden = ClampGoldenRerollPercent(goldenPercent);
		int special = GetSpecialGoldenChancePercent(golden);
		int denominator = 100 - golden;
		return denominator > 0 && special > 0 && roll >= 0 && roll < special;
	}

	internal static int GetSpecialGoldenRollDenominator(int goldenPercent) => 100 - ClampGoldenRerollPercent(goldenPercent);

	internal static bool IsSpecialGoldenRerollEligibleRarity(HextechRarityTier rarity) => rarity is HextechRarityTier.Silver or HextechRarityTier.Gold;

	internal static bool IsRemovedPotion(Player player, PotionModel potion)
	{
		return TryGetExchange(player) is { } exchange && exchange.Removed.Includes(potion);
	}

	internal static bool IsGainedPotion(Player player, PotionModel potion)
	{
		return TryGetExchange(player) is { } exchange && exchange.Gained.Includes(potion);
	}

	internal static Type? GetRemovedPotionType(Player player)
	{
		return TryGetExchange(player) is { } exchange ? exchange.Removed.Potions.SingleOrDefault() : null;
	}

	internal static Type? GetGainedPotionType(Player player)
	{
		return TryGetExchange(player) is { } exchange ? exchange.Gained.Potions.SingleOrDefault() : null;
	}

	/// <summary>按权重表选择下标（roll 0 ≤ roll &lt; totalWeight）。</summary>
	internal static int SelectWeightedIndex(IReadOnlyList<int> weights, int roll)
	{
		for (int i = 0; i < weights.Count; i++)
		{
			if (roll < weights[i])
			{
				return i;
			}

			roll -= weights[i];
		}

		return Math.Max(0, weights.Count - 1);
	}
}

internal sealed record RzdiyHex068Exchange(RzdiyHex068Archetype Removed, RzdiyHex068Archetype Gained);
