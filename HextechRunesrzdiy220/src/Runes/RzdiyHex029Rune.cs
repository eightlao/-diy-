using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Saves;

namespace HextechRunesrzdiy220;

/// <summary>「升级：新生之喜」候选池：无色战斗池 + 全部卡池里的可生成先古牌。</summary>
internal static class RzdiyHex029Rules
{
	/// <summary>先古牌分布在 EventCardPool 与各角色池（含愚者）；枚举全部卡池，避免漏掉共享先古牌。</summary>
	internal static IEnumerable<CardPoolModel> AncientSourcePools() => ModelDb.AllCardPools;

	/// <summary>先古牌候选条件：先古稀有度、非 ArchaicTooth 转化牌、允许在战斗内生成。</summary>
	internal static bool IsEligibleAncient(CardModel card)
	{
		return card.Rarity == CardRarity.Ancient
			&& ArchaicTooth.TranscendenceCards.All(transcendence => transcendence.Id != card.Id)
			&& card.CanBeGeneratedInCombat;
	}

	/// <summary>无色池与先古池合并、按卡片 ID 去重；解锁/多人约束由调用方先过滤，这里统一检查 IsAllowedInRun。</summary>
	internal static List<CardModel> CombineCandidates(
		IEnumerable<CardModel> colorless,
		IEnumerable<CardModel> ancients,
		Func<CardModel, bool> isAllowedInRun)
	{
		return colorless.Concat(ancients)
			.Where(isAllowedInRun)
			.DistinctBy(static card => card.Id)
			.ToList();
	}

	internal static List<CardModel> BuildCandidates(Player owner)
	{
		var unlockState = owner.UnlockState;
		var multiplayerConstraint = owner.RunState.CardMultiplayerConstraint;
		List<CardModel> colorless = CardFactory.FilterForCombat(
			ModelDb.CardPool<ColorlessCardPool>().GetUnlockedCards(unlockState, multiplayerConstraint)).ToList();
		IEnumerable<CardModel> ancients = AncientSourcePools()
			.SelectMany(pool => pool.GetUnlockedCards(unlockState, multiplayerConstraint))
			.Where(IsEligibleAncient);
		HashSet<Type>? removed = RzdiyHex068Rules.TryGetExchange(owner)?.Removed.Cards;
		return CombineCandidates(colorless, ancients, card => card.IsAllowedInRun(owner.RunState) && removed?.Contains(card.GetType()) != true);
	}
}

/// <summary>「升级：新生之喜」（储君）：新生之喜还可以随机生成先古牌；拾起时将一张新生之喜加入牌组。</summary>
public sealed class RzdiyHex029Rune : CardUpgradeRuneBase<BundleOfJoy>
{
	protected override bool IsAvailableForCharacter(Player player) => PackHexRune.IsCharacterAllowed(GetType(), player);

	public override async Task AfterObtained()
	{
		await base.AfterObtained();
		Flash();
	}

	/// <summary>新生之喜从无色牌加先古牌里生成。</summary>
	/// <remarks>
	/// 原版在 <c>OnPlay</c> 里直接从无色牌池抽牌，没有 Hook 能改候选；<see cref="CardFactory.FilterForCombat"/> 会剔除先古牌，
	/// 因此只在持有者打出时跳过原版：无色牌仍走原版战斗过滤，先古牌从全部卡池单独收集并按相同条件过滤，最后合并去重共用稳定抽取。
	/// 候选池占比决定概率；持有者、表现/数字与正常 BundleOfJoy 一致，只改候选与稳定随机。
	/// </remarks>
	[HarmonyPatch(typeof(BundleOfJoy), "OnPlay", typeof(PlayerChoiceContext), typeof(CardPlay))]
	[PackPatch("rune.rzdiy-029.ancient-generation", "升级：新生之喜", Hexes = [typeof(RzdiyHex029Rune)], CopiesVanillaLogic = true)]
	private static class AncientGenerationPatch
	{
		[HarmonyPrefix]
		[HarmonyPriority(Priority.Low)]
		private static bool Prefix(BundleOfJoy __instance, ref Task __result)
		{
			if (__instance.Owner.GetRelic<RzdiyHex029Rune>() == null)
			{
				return true;
			}

			__result = GenerateAsync(__instance, __instance.Owner);
			return false;
		}

		private static async Task GenerateAsync(BundleOfJoy bundle, Player owner)
		{
			if (owner.Creature.IsDead || owner.Creature.CombatState is not { } combatState)
			{
				return;
			}

			IEnumerable<CardModel> generated = HextechStableRandom.PickDistinct(
				RzdiyHex029Rules.BuildCandidates(owner),
				bundle.DynamicVars.Cards.IntValue,
				(RunState)owner.RunState,
				HextechStableRandom.CardKey,
				"rdiy-029-bundle",
				HextechStableRandom.PlayerKey(owner),
				bundle.CurrentPlayIndex.ToString(),
				combatState.RoundNumber.ToString())
				.Select(canonical => combatState.CreateCard(canonical, owner));
			await HextechCardGeneration.AddGeneratedCardsToCombat(generated, PileType.Hand, addedByPlayer: true);
		}

	}
}
