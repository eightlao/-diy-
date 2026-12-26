using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Saves;

namespace HextechRunesrzdiy220;

/// <summary>「升级：新生之喜」（储君）：新生之喜还可以随机生成先古牌；拾起时将一张新生之喜加入牌组。</summary>
public sealed class RzdiyHex029Rune : PackHexRune
{
	protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<BundleOfJoy>()];

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Flash();
		CardModel card = Owner.RunState.CreateCard<BundleOfJoy>(Owner);
		CardPileAddResult result = await CardPileCmd.Add(card, PileType.Deck);
		SaveManager.Instance.MarkCardAsSeen(card);
		CardCmd.PreviewCardPileAdd(result, 2f);
	}

	/// <summary>新生之喜从无色牌加先古牌里生成。</summary>
	/// <remarks>
	/// 原版在 <c>OnPlay</c> 里直接从无色牌池抽牌，没有 Hook 能改候选；战斗内生成的公共过滤又会剔除先古牌，
	/// 因此只在持有者打出时跳过原版，按原版的条件自己组候选池。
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
				BuildCandidates(owner),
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

		private static List<CardModel> BuildCandidates(Player owner)
		{
			// 自己职业没有可用的先古牌时，用所有职业的。
			List<CardModel> ancients = GetAncients(owner, owner.Character);
			if (ancients.Count == 0)
			{
				ancients = ModelDb.AllCharacters.SelectMany(character => GetAncients(owner, character)).ToList();
			}

			return CardFactory.FilterForCombat(ModelDb.CardPool<ColorlessCardPool>()
					.GetUnlockedCards(owner.UnlockState, owner.RunState.CardMultiplayerConstraint))
				.Concat(ancients.Where(static card => card.CanBeGeneratedInCombat))
				.Where(card => card.IsAllowedInRun(owner.RunState))
				.DistinctBy(static card => card.Id)
				.ToList();
		}

		private static List<CardModel> GetAncients(Player owner, CharacterModel character)
		{
			return character.CardPool
				.GetUnlockedCards(owner.UnlockState, owner.RunState.CardMultiplayerConstraint)
				.Where(static card => card.Rarity == CardRarity.Ancient && !ArchaicTooth.TranscendenceCards.Contains(card))
				.ToList();
		}
	}
}
