using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Saves;

namespace HextechRunesrzdiy180;

/// <summary>你的新生之喜可以额外随机生成先古卡，拾起时将一张新生之喜加入牌组</summary>
public sealed partial class RzdiyHex029Rune : RzdiyHexBatchRune
{
	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<BundleOfJoy>()
	];

	protected override bool IsRoleAllowed(Player player) => IsRegentPlayer(player);

	public override async Task AfterObtained()
	{
		Flash();
		CardModel card = Owner.RunState.CreateCard<BundleOfJoy>(Owner);
		CardPileAddResult result = await CardPileCmd.Add(card, PileType.Deck);
		SaveManager.Instance.MarkCardAsSeen(card);
		CardCmd.PreviewCardPileAdd(result, 2f);
	}

	// 把先古牌池并入原版的无色牌池：照原版生成 count 张牌，但候选池里含先古卡，因此有概率抽出先古牌。
	// 原版 CardFactory.FilterForCombat 会剔除 Ancient，所以按同一套“战斗可生成+本局可用”的条件自己合并过滤；稳定随机保证多端同结果。
	[HarmonyPatch(typeof(BundleOfJoy), "OnPlay")]
	private static class BundleOfJoyAncientGenerationPatch
	{
		[HarmonyPrefix]
		private static bool Prefix(BundleOfJoy __instance, ref Task __result)
		{
			Player? owner = __instance.Owner;
			if (owner == null || owner.GetRelic<RzdiyHex029Rune>() == null)
			{
				return true;
			}

			__result = GenerateFromCombinedPoolAsync(__instance, owner);
			return false;
		}

		private static async Task GenerateFromCombinedPoolAsync(BundleOfJoy bundle, Player owner)
		{
			if (owner.Creature.IsDead || owner.Creature.CombatState is not HextechCombatState combatState)
			{
				return;
			}

			List<CardModel> pool = BuildCombinedGenerationPool(owner);
			if (pool.Count == 0)
			{
				return;
			}

			int count = bundle.DynamicVars.Cards.IntValue;
			List<CardModel> generated = HextechStableRandom.PickDistinct(
				pool,
				count,
				(RunState)owner.RunState,
				HextechStableRandom.CardKey,
				"rdiy-029-bundle",
				HextechStableRandom.PlayerKey(owner),
				bundle.CurrentPlayIndex.ToString(),
				combatState.RoundNumber.ToString())
				.Select(canonical => combatState.CreateCard(canonical, owner))
				.ToList();
			if (generated.Count == 0)
			{
				return;
			}

			await HextechCardGeneration.AddGeneratedCardsToCombat(generated, PileType.Hand, addedByPlayer: true);
		}

		private static List<CardModel> BuildCombinedGenerationPool(Player owner)
		{
			// 原本的无色池：与 CardFactory.GetDistinctForCombat 相同的 FilterForRun + FilterForCombat 条件。
			List<CardModel> pool = CardFactory.FilterForCombat(
					ModelDb.CardPool<ColorlessCardPool>().GetUnlockedCards(owner.UnlockState, owner.RunState.CardMultiplayerConstraint))
				.Where(card => card.IsAllowedInRun(owner.RunState))
				.ToList();

			// 先古牌池：沿用“角色池里可解锁的 Ancient”口径（空时回退全部角色），并应用同套战斗可生成/本局可用过滤。
			List<CardModel> ancientPool = owner.Character.CardPool
				.GetUnlockedCards(owner.UnlockState, owner.RunState.CardMultiplayerConstraint)
				.Where(static card => card.Rarity == CardRarity.Ancient && !ArchaicTooth.TranscendenceCards.Contains(card))
				.ToList();
			if (ancientPool.Count == 0)
			{
				ancientPool = ModelDb.AllCharacters
					.SelectMany(character => character.CardPool.GetUnlockedCards(owner.UnlockState, owner.RunState.CardMultiplayerConstraint))
					.Where(static card => card.Rarity == CardRarity.Ancient && !ArchaicTooth.TranscendenceCards.Contains(card))
					.DistinctBy(static card => card.Id)
					.ToList();
			}

			pool.AddRange(ancientPool.Where(card => card.CanBeGeneratedInCombat && card.IsAllowedInRun(owner.RunState)));
			return pool.DistinctBy(static card => card.Id).ToList();
		}
	}
}
