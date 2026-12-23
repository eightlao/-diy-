using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models.Relics;
using PaelsLegion = MegaCrit.Sts2.Core.Models.Relics.PaelsLegion;

namespace HextechRunesrzdiy180;

/// <summary>「尖端发明家」（通用）：拾起时获得四件随机的计数遗物；每回合开始时，你的所有计数遗物计数加 2，数满时立即触发效果。</summary>
/// <remarks>
/// 原版遗物的规则在 <c>.Counters.cs</c>，其他模组的遗物在 <c>.ModdedCounters.cs</c>。
/// 海克斯与锻造器一概不加：它们显示的数字是叠层数、任务进度或历史统计，加 2 会永久改变效果。
/// </remarks>
public sealed partial class RzdiyHex094Rune : PackHexRune
{
	private const int CounterBonus = 2;
	private const int GrantedRelicCount = 4;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		List<RelicModel> pool = ModelDb.AllRelics
			.Where(IsGrantable)
			.Where(relic => Owner.Relics.All(owned => owned.Id != relic.Id))
			.DistinctBy(static relic => relic.Id)
			.ToList();
		List<RelicModel> picked = HextechStableRandom.PickDistinct(
			pool,
			GrantedRelicCount,
			(RunState)Owner.RunState,
			static relic => relic.Id.Entry,
			"rzdiy-hex094-counter-relics",
			HextechStableRandom.PlayerKey(Owner));
		if (picked.Count == 0)
		{
			return;
		}

		Flash();
		await RelicBundleGrantHelper.GrantRelics(Owner, picked.Select(static relic => relic.GetType()));
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner || Owner.Creature.IsDead)
		{
			return;
		}

		if (await AdvanceCountersAsync(choiceContext, Owner.Relics.ToList().Where(IsAdvancedOnTurnStart)))
		{
			Flash();
		}
	}

	// 开信刀从第二回合起在 AfterSideTurnStart 里清零，比 AfterPlayerTurnStart 晚，只能等它清零之后再加。
	public override async Task AfterSideTurnStartLate(CombatSide side, IReadOnlyList<Creature> participants, HextechCombatState combatState)
	{
		if (!participants.Contains(Owner.Creature) || Owner.Creature.IsDead || Owner.PlayerCombatState?.TurnNumber is null or 1)
		{
			return;
		}

		await AdvanceCountersAsync(new BlockingPlayerChoiceContext(), Owner.Relics.OfType<LetterOpener>().ToList());
	}

	/// <summary>苦无、手里剑、锁镰只在战斗中显示计数，拾起海克斯时通常不在战斗里，要单独列出。</summary>
	private static bool IsGrantable(RelicModel relic)
	{
		return (relic.ShowCounter || relic is Kunai or Shuriken or Kusarigama)
			&& relic.Rarity is RelicRarity.Common or RelicRarity.Uncommon or RelicRarity.Rare
			&& !IsHextech(relic);
	}

	/// <summary>佩尔的士兵显示的是格挡翻倍的冷却，加 2 会让冷却永远走不完；开信刀见 <see cref="AfterSideTurnStartLate"/>。</summary>
	private static bool IsAdvancedOnTurnStart(RelicModel relic)
	{
		return relic.ShowCounter && relic is not (PaelsLegion or LetterOpener) && !IsHextech(relic);
	}

	private static bool IsHextech(RelicModel relic)
	{
		return relic is HextechRelicBase || HextechRunesApi.IsHextechRelic(relic);
	}

	/// <remarks>天鹅绒颈圈没有计数字段，已打出的牌数每次从战斗历史里数，只能改读数；限额内还能打的牌因此少两张。</remarks>
	[HarmonyPatch(typeof(VelvetChoker), "GetCardsPlayedThisTurn")]
	[PackPatch("rune.rzdiy-094.velvet-choker", "尖端发明家-天鹅绒颈圈计数", Hexes = [typeof(RzdiyHex094Rune)])]
	private static class VelvetChokerCounterPatch
	{
		[HarmonyPostfix]
		private static void Postfix(VelvetChoker __instance, ref int __result)
		{
			// 商店和奖励里还没归属的遗物也会显示计数，此时没有 Owner。
			if (CombatManager.Instance.IsInProgress && __instance.Owner?.GetRelic<RzdiyHex094Rune>() != null)
			{
				__result = Math.Min(__instance.DynamicVars.Cards.IntValue, __result + CounterBonus);
			}
		}
	}
}
