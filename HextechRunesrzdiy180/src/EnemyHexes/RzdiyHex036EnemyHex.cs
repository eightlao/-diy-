using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using System.Runtime.CompilerServices;

namespace HextechRunesrzdiy180;

// ============================================================================
// 036 认知偏差（敌方，金色，一层不出现）
// 原文：将你上1/2/3张获得的牌变化带有固有的认知偏差。
// 敌方海克斯取得（落定）后，把每名玩家牌组最后 1/2/3 张获得的牌（牌组顺序）变为
// 「认知偏差」并使其获得固有。和 RzdiyHex035Rune 一样用持久固有追踪，防止读档/重进战斗丢词条。
// 2026-12-21：触发节点改为「拿到就触发」——挂在 HextechMayhemModifier.SetMonsterHexesForAct postfix。
// 2026-12-21 round110：isAvailable 加「所有玩家角色都是故障机器人时不出现」（Is036Available）。
// 仅当该 stage 的最终列表从无到有出现 035 时触发一次；不再挂 AfterRoomEntered，因此 QuickSL/重启房间
// 读档重进不会重复变化（旧实现会在重进第一个房间时多赛牌）。后续幕沿用时不重复触发。
// ============================================================================

internal static class RzdiyHex036Activation
{
	private static readonly ConditionalWeakTable<IRunState, HashSet<int>> AppliedStages = new();
	private static readonly object Gate = new();

	/// <summary>SetMonsterHexesForAct postfix 调用：只有 035 从“之前没有”变为“这次有”才触发一次。</summary>
	internal static void TryScheduleFromHexSet(object? modifier, int stageIndex)
	{
		if (modifier == null)
		{
			return;
		}

		try
		{
			Type modifierType = modifier.GetType();
			int? kind = PackEnemyHexState.FindKind(typeof(RzdiyHex035Rune));
			if (kind is not { } wanted)
			{
				return;
			}

			object? nowList = modifierType.GetMethod("GetMonsterHexesForAct", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
				?.Invoke(modifier, [stageIndex]);
			object? beforeList = modifierType.GetMethod("GetActiveMonsterHexesBeforeAct", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
				?.Invoke(modifier, [stageIndex]);
			if (!ContainsHexKind(nowList, wanted) || ContainsHexKind(beforeList, wanted))
			{
				return;
			}

			IRunState? runState = modifierType.GetProperty("ActiveRunState", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
				?.GetValue(modifier) as IRunState;
			if (runState == null)
			{
				return;
			}

			lock (Gate)
			{
				if (!AppliedStages.GetOrCreateValue(runState).Add(stageIndex))
				{
					return;
				}
			}

			PackLog.Info("RzdiyHex036", $"acquired at stage={stageIndex}; apply immediately");
			TaskHelper.RunSafely(ApplyAsync(runState));
		}
		catch (Exception ex)
		{
			PackLog.Warn("RzdiyHex036", $"acquire trigger failed: {ex.GetType().Name}: {ex.Message}");
		}
	}

	private static bool ContainsHexKind(object? listValue, int kind)
	{
		if (listValue is not System.Collections.IEnumerable list)
		{
			return false;
		}

		foreach (object? value in list)
		{
			if (value != null && Convert.ToInt32(value) == kind)
			{
				return true;
			}
		}

		return false;
	}

	private static async Task ApplyAsync(IRunState runState)
	{
		int count = RzdiyEnemyHexShared.TierValue(runState, 1, 2, 3);
		foreach (Player player in runState.Players)
		{
			if (player.Creature.IsDead)
			{
				continue;
			}

			// 牌组底层按获得顺序追加；「上 N 张获得的牌」= 牌组末尾 N 张尚可变化、且不是认知偏差的牌。
			List<CardModel> candidates = player.Deck.Cards
				.Where(static card => card.IsTransformable && card is not BiasedCognition)
				.TakeLast(count)
				.ToList();
			if (candidates.Count == 0)
			{
				continue;
			}

			List<CardTransformation> transformations = new(candidates.Count);
			foreach (CardModel card in candidates)
			{
				CardModel replacement = player.RunState.CreateCard<BiasedCognition>(player);
				transformations.Add(CardTransformUpgradeHelper.CreateFixedReplacementTransformation(card, replacement));
			}

			IEnumerable<CardPileAddResult> results = await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout);
			foreach (CardPileAddResult result in results)
			{
				CardModel transformed = result.cardAdded;
				if (transformed == null)
				{
					continue;
				}

				HextechRunesApi.TrackPersistentInnate(transformed);
				CardCmd.ApplyKeyword(transformed, CardKeyword.Innate);
			}
		}
	}
}

/// <summary>036 的占位 Power：真正的一次性变化在 RzdiyHex036Activation；只保留读档后恢复固有词条用。</summary>
public sealed class RzdiyHex036EnemyPower : PowerModel
{
	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override bool IsVisibleInternal => false;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => Array.Empty<IHoverTip>(); // 文本严格对齐 H：不显示额外悬浮提示

	public override Task AfterCardEnteredCombat(CardModel card)
	{
		if (card.Owner is Player
			&& card.DeckVersion != null
			&& HextechRunesApi.IsPersistentInnateTracked(card.DeckVersion)
			&& !card.Keywords.Contains(CardKeyword.Innate))
		{
			HextechRunesApi.RestorePersistentInnate(card);
		}

		return Task.CompletedTask;
	}
}

// ============================================================================
// 036 拿到就触发：HextechMayhemModifier.SetMonsterHexesForAct postfix（动态反射，不改本体）
// 只在 035 从无到有进入某个 stage 的最终敌方海克斯列表时调度；设置界面确认之前不会提前触发。
// ============================================================================

[HarmonyPatch]
internal static class RzdiyHex036EnemyHexAcquiredHook
{
	[HarmonyTargetMethod]
	private static MethodBase? TargetMethod()
	{
		Type? modifierType = typeof(HextechRelicBase).Assembly.GetType("HextechRunes.HextechMayhemModifier");
		return modifierType?
			.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
			.FirstOrDefault(static method => method.Name == "SetMonsterHexesForAct" && method.GetParameters().Length == 2);
	}

	[HarmonyPostfix]
	private static void Postfix(object __instance, object[] __args)
	{
		try
		{
			if (__args.Length > 0)
			{
				RzdiyHex036Activation.TryScheduleFromHexSet(__instance, Convert.ToInt32(__args[0]));
			}
		}
		catch (Exception ex)
		{
			PackLog.Warn("RzdiyEnemy13", $"036 acquire hook failed: {ex.GetType().Name}: {ex.Message}");
		}
	}
}
