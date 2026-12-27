using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunesrzdiy220;

/// <summary>「瓦库的契约」（通用，限一层）：瓦库不再作为先古之民出现；每幕的先古之民之后，下一个事件变为瓦库，选择任一选项时获得全部选项的遗物。</summary>
/// <remarks>
/// 状态依次为：经过先古之民后挂起额外的瓦库 → 下一个事件替换为瓦库 → 进入它的房间时放行 → 进入其他房间后重新禁止。
/// 先古之民是全队共用的事件，因此只要有一名玩家持有，对所有玩家都生效。
/// </remarks>
public sealed class VakuuContractRune : PackHexRune
{
	/// <summary>已经过先古之民，下一个事件应替换为瓦库。</summary>
	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public bool SavedPendingBonusVakuu { get; set; }

	/// <summary>当前房间是本海克斯安排的瓦库，不拦截。</summary>
	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public bool SavedAllowInjectedVakuu { get; set; }

	// 限一层（第一幕）出现：非一层不再作为候选出现；已持有过也不再出现。
	protected override bool IsSelectable(Player player)
	{
		return player.RunState.CurrentActIndex == 0 && player.GetRelic<VakuuContractRune>() == null;
	}

	// 选择海克斯时已经过了本幕的先古之民，所以拿到后立即挂起，本幕也有额外的瓦库。
	public override Task AfterObtained()
	{
		SavedPendingBonusVakuu = true;
		SavedAllowInjectedVakuu = false;
		ReplaceVakuuAncients();
		Flash();
		return Task.CompletedTask;
	}

	public override EventModel ModifyNextEvent(EventModel currentEvent)
	{
		return currentEvent is not AncientEventModel
			&& Owner.RunState.Players.Any(static player => player.GetRelic<VakuuContractRune>()?.SavedPendingBonusVakuu == true)
				? ModelDb.AncientEvent<Vakuu>()
				: currentEvent;
	}

	// 事件在进入房间之后才生成选项，此时放行正好赶上。每位持有者的遗物各自更新，避免其中一份仍在拦截。
	public override Task BeforeRoomEntered(AbstractRoom room)
	{
		if (room is EventRoom { CanonicalEvent: Vakuu } && Owner.RunState.CurrentMapPoint?.PointType != MapPointType.Ancient)
		{
			SavedPendingBonusVakuu = false;
			SavedAllowInjectedVakuu = true;
		}

		return Task.CompletedTask;
	}

	public override bool ShouldAllowAncient(Player player, AncientEventModel ancient)
	{
		return ancient is not Vakuu || SavedAllowInjectedVakuu;
	}

	public override Task AfterRoomEntered(AbstractRoom room)
	{
		switch (room)
		{
			case EventRoom { CanonicalEvent: Vakuu }:
				break;
			case EventRoom { CanonicalEvent: AncientEventModel }:
				SavedPendingBonusVakuu = true;
				SavedAllowInjectedVakuu = false;
				break;
			default:
				SavedAllowInjectedVakuu = false;
				break;
		}

		return Task.CompletedTask;
	}

	/// <summary>把当前幕及以后各幕抽中的瓦库换成其他先古之民。</summary>
	/// <remarks>各幕的先古之民在开局时就已抽好，<see cref="ShouldAllowAncient"/> 只能让瓦库没有选项，不能换人。</remarks>
	private void ReplaceVakuuAncients()
	{
		IRunState runState = Owner.RunState;
		for (int actIndex = Math.Max(0, runState.CurrentActIndex); actIndex < runState.Acts.Count; actIndex++)
		{
			ActModel act = runState.Acts[actIndex];
			if (act.Ancient is not Vakuu)
			{
				continue;
			}

			AncientEventModel[] candidates = GetReplacements(act.GetUnlockedAncients(runState.UnlockState));
			if (candidates.Length == 0)
			{
				candidates = GetReplacements(runState.UnlockState.SharedAncients);
			}

			if (candidates.Length == 0)
			{
				PackLog.Warn("VakuuContract", $"No other ancient is available to replace Vakuu in act {actIndex}.");
				continue;
			}

			HashSet<ModelId> used = runState.Acts.Take(actIndex).Select(static previous => previous.Ancient.Id).ToHashSet();
			act.GetRoomsDebug().Ancient = candidates.FirstOrDefault(ancient => !used.Contains(ancient.Id)) ?? candidates[0];
		}
	}

	// 固定排序，使各端选中同一个先古之民。
	private static AncientEventModel[] GetReplacements(IEnumerable<AncientEventModel> ancients)
	{
		return ancients
			.Where(static ancient => ancient is not Vakuu)
			.OrderBy(static ancient => ancient.Id.Entry, StringComparer.Ordinal)
			.ToArray();
	}

	/// <summary>选择瓦库的一个选项后，依次获得其余选项的遗物。</summary>
	[HarmonyPatch(typeof(EventOption), nameof(EventOption.Chosen))]
	[PackPatch("rune.vakuu-contract.all-options", "瓦库的契约", Hexes = [typeof(VakuuContractRune)])]
	private static class AllOptionsPatch
	{
		// 选项执行后会被清空，要在执行前记下其余的遗物。
		[HarmonyPrefix]
		private static void Prefix(EventOption __instance, out (Player Owner, List<RelicModel> Relics)? __state)
		{
			__state = null;
			try
			{
				if (RunManager.Instance.DebugOnlyGetState()?.CurrentRoom is not EventRoom)
				{
					return;
				}

				Vakuu? vakuu = RunManager.Instance.EventSynchronizer.Events
					.OfType<Vakuu>()
					.FirstOrDefault(vakuu => vakuu.CurrentOptions.Contains(__instance));
				if (vakuu?.Owner is { } owner && owner.GetRelic<VakuuContractRune>() != null)
				{
					__state = (owner, vakuu.CurrentOptions
						.Where(option => option != __instance)
						.Select(static option => option.Relic)
						.OfType<RelicModel>()
						.Where(relic => IsAllowedForGrant(relic, owner))
						.ToList());
				}
			}
			catch (Exception ex)
			{
				// 前缀抛错会让原版 EventOption.Chosen 整个被跳过（事件卡死/黑屏）；失败时退回原版单选项行为。
				__state = null;
				PackLog.Warn("VakuuContract", $"all-options prefix skipped: option={__instance?.TextKey} error={ex.GetType().Name}: {ex.Message}");
			}
		}

		[HarmonyPostfix]
		private static void Postfix((Player Owner, List<RelicModel> Relics)? __state, ref Task __result)
		{
			if (__state is { } state)
			{
				__result = GrantRemainingAsync(__result, state.Owner, state.Relics);
			}
		}

		/// <summary>
		/// 全选项发放也要尊重本局是否允许该遗物：单人局的「巨大卷轴」（多人专属）没有可用选项，拿到会卡住。
		/// 多人局的「羽翼之靴」虽然被原版 IsAllowed 限定单人，但这里保留，并由
		/// 飞翔之火的多人补丁（RzdiyHex073Rune.WingedBootsMultiplayerPatch）按同一规则放行。
		/// </summary>
		private static bool IsAllowedForGrant(RelicModel relic, Player owner)
		{
			return relic.IsAllowed(owner.RunState) || relic is WingedBoots;
		}

		private static async Task GrantRemainingAsync(Task original, Player owner, List<RelicModel> relics)
		{
			await original;
			foreach (RelicModel relic in relics.TakeWhile(_ => !owner.Creature.IsDead))
			{
				try
				{
					await RelicCmd.Obtain(relic, owner);
				}
				catch (Exception ex)
				{
					// 某件“其余遗物”的拾取效果抛错不能中断整个事件流程（事件停在半途会黑屏/软锁）；记日志后继续下一件。
					PackLog.Warn("VakuuContract", $"remaining relic grant failed: relic={relic.Id.Entry} owner={owner.NetId} error={ex.GetType().Name}: {ex.Message}");
				}
			}
		}
	}
}
