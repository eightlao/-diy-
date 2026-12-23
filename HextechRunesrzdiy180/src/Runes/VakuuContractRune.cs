using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Models.Events;

namespace HextechRunes;

/// <summary>
/// 瓦库的契约（通用，棱彩，限一层）：瓦库不再作为先古之民出现；每层的先古之民之后额外增加一个瓦库，
/// 选择瓦库选项时获得本次出现的全部选项奖励。
/// 
/// 实现边界（尽力版）：
/// 1) ShouldAllowAncient 拦下原版瓦库作为先古之民（被它踩到的原版瓦库事件只会剩下 Proceed）。
/// 2) 经过本幕先古之民（非瓦库）后挂起“额外瓦库”；ModifyNextEvent 把下一个普通事件替换为瓦库（原版没有
///    先古结束后立刻插入另一个事件房的 Hook；因此是“之后的下一个事件”，而不是同一格立刻接一场）。
/// 3) 事件选项被选中后，经 EventOption.Chosen 的 Postfix 依次用 RelicCmd.Obtain 发放本次生成的其余选项遗物。
/// </summary>
public sealed class VakuuContractRune : HextechRelicBase
{
	private bool _pendingBonusVakuu;
	private bool _allowInjectedVakuu;

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public bool SavedPendingBonusVakuu
	{
		get => _pendingBonusVakuu;
		set => _pendingBonusVakuu = value;
	}

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public bool SavedAllowInjectedVakuu
	{
		get => _allowInjectedVakuu;
		set => _allowInjectedVakuu = value;
	}

	public override bool IsAvailableForPlayer(Player player)
	{
		// 通用（限一层）：已持有就不再作为候选。
		return player.GetRelic<VakuuContractRune>() == null;
	}

	/// <summary>
	/// 海克斯选择在当幕先古之民结束之后进行；此时 AfterRoomEntered 已经错过了本次先古，
	/// 必须在这里补挂“下一次事件 = 额外瓦库”。否则拿到契约的当幕不会出现额外瓦库。
	/// </summary>
	public override Task AfterObtained()
	{
		_pendingBonusVakuu = true;
		_allowInjectedVakuu = false;
		ReplaceFutureVakuuAncients();
		Flash();
		HextechLog.Info("VakuuContract", "AfterObtained: armed pending bonus Vakuu for the next event; future Vakuu ancients replaced.");
		return Task.CompletedTask;
	}

	/// <summary>
	/// 三幕的先古之民在开局 GenerateRooms 时已经一次性抽好；ShouldAllowAncient 只会把已选中的瓦库变成空壳，
	/// 并不能阻止它被抽中。拿到契约后，把当前及未来所有仍为 Vakuu 的 Ancient 槽位换成另一个已解锁先古，
	/// 才能真正做到“瓦库不会再作为先古之民出现”。
	/// </summary>
	private void ReplaceFutureVakuuAncients()
	{
		IRunState runState = Owner.RunState;
		for (int actIndex = Math.Max(0, runState.CurrentActIndex); actIndex < runState.Acts.Count; actIndex++)
		{
			ActModel act = runState.Acts[actIndex];
			if (act.Ancient is not Vakuu) continue;

			List<AncientEventModel> candidates = act.GetUnlockedAncients(runState.UnlockState)
				.Where(static ancient => ancient is not Vakuu)
				.ToList();
			if (candidates.Count == 0)
			{
				candidates = runState.UnlockState.SharedAncients.Where(static ancient => ancient is not Vakuu).ToList();
			}
			if (candidates.Count == 0)
			{
				HextechLog.Warn("VakuuContract", $"No non-Vakuu ancient available for act {actIndex}; cannot replace Vakuu ancient.");
				continue;
			}

			// 各客户端必须选中同一个替代先古：按 Id.Entry 固定排序后再取候选。
			candidates = candidates.OrderBy(static a => a.Id.Entry, System.StringComparer.Ordinal).ToList();
			HashSet<string> used = runState.Acts.Take(actIndex)
				.Select(static a => a.Ancient.Id.Entry)
				.ToHashSet(StringComparer.Ordinal);
			AncientEventModel replacement = candidates.FirstOrDefault(a => !used.Contains(a.Id.Entry)) ?? candidates[0];
			act.GetRoomsDebug().Ancient = replacement;
			HextechLog.Info("VakuuContract", $"Replaced Vakuu ancient slot for act {actIndex} with {replacement.Id.Entry}.");
		}
	}

	public override bool ShouldAllowAncient(Player player, AncientEventModel ancient)
	{
		if (ancient is not Vakuu)
		{
			return true;
		}

		// 多人同一场先古是所有玩家的共享 canonical 事件：不能只对「契约持有者」一个人拦，否则同房其它玩家仍能看到原版瓦库。
		// 只要有人持有契约且当前不是 ModifyNextEvent 注入的瓦库，就对全队拦下。
		if (_allowInjectedVakuu)
		{
			return true;
		}

		return Owner is not { } owner
			|| owner.RunState.Players.All(static p => p.GetRelic<VakuuContractRune>() == null);
	}

	public override Task AfterRoomEntered(AbstractRoom room)
	{
		if (room is EventRoom { CanonicalEvent: AncientEventModel ancient })
		{
			if (ancient is Vakuu)
			{
				return Task.CompletedTask;
			}

			// 经过本幕真正的先古之民：挂起之后额外安排的一场瓦库。
			_pendingBonusVakuu = true;
			_allowInjectedVakuu = false;
			return Task.CompletedTask;
		}

		// 离开（额外）瓦库事件后，重新禁止原版瓦库出现。
		_allowInjectedVakuu = false;
		return Task.CompletedTask;
	}

	public override EventModel ModifyNextEvent(EventModel currentEvent)
	{
		if (currentEvent is Vakuu)
		{
			return currentEvent;
		}

		if (currentEvent is AncientEventModel)
		{
			return currentEvent;
		}

		if (Owner is not { } owner || owner.RunState.Players.All(static p => p.GetRelic<VakuuContractRune>() is not { } rune || !rune._pendingBonusVakuu))
		{
			return currentEvent;
		}

		// 多人：把「这次注入瓦库」的许可与 pending 同步到所有契约持有者（同一玩家列表/同一顺序），
		// 否则 ModifyNextEvent 只对第一个实例生效后，第二个持有者的 _allowInjectedVakuu 仍为 false，
		// 其 ShouldAllowAncient 会把这一场注入瓦库挡成只剩 Proceed。
		foreach (Player p in owner.RunState.Players)
		{
			if (p.GetRelic<VakuuContractRune>() is { } rune)
			{
				rune._pendingBonusVakuu = false;
				rune._allowInjectedVakuu = true;
			}
		}

		return ModelDb.AncientEvent<Vakuu>();
	}

	[HarmonyPatch(typeof(EventOption), nameof(EventOption.Chosen))]
	[HextechPatch("rune.vakuu-contract.all-options", "瓦库的契约", Rune = typeof(VakuuContractRune))]
	private static class VakuuAllOptionsPatch
	{
		private sealed class GrantState
		{
			public Player Owner = null!;
			public List<RelicModel> Relics = [];
		}

		[HarmonyPrefix]
		private static void Prefix(EventOption __instance, out GrantState? __state)
		{
			__state = null;
			if (RunManager.Instance?.DebugOnlyGetState()?.CurrentRoom is not EventRoom)
			{
				return;
			}

			EventSynchronizer synchronizer = RunManager.Instance.EventSynchronizer;
			if (synchronizer == null)
			{
				return;
			}

			foreach (EventModel eventModel in synchronizer.Events)
			{
				if (eventModel is not Vakuu
					|| eventModel.Owner is not { } owner
					|| owner.GetRelic<VakuuContractRune>() == null
					|| !eventModel.CurrentOptions.Contains(__instance))
				{
					continue;
				}

				List<RelicModel> relics = eventModel.CurrentOptions
					.Where(option => !ReferenceEquals(option, __instance))
					.Select(option => option.Relic)
					.OfType<RelicModel>()
					.ToList();
				if (relics.Count == 0)
				{
					return;
				}

				__state = new GrantState { Owner = owner, Relics = relics };
				return;
			}
		}

		[HarmonyPostfix]
		private static void Postfix(GrantState? __state, ref Task __result)
		{
			if (__state != null)
			{
				__result = GrantRemainingOptionsAsync(__result, __state);
			}
		}

		private static async Task GrantRemainingOptionsAsync(Task original, GrantState state)
		{
			await original;
			foreach (RelicModel relic in state.Relics)
			{
				if (state.Owner.Creature.IsDead)
				{
					break;
				}

				await RelicCmd.Obtain(relic, state.Owner);
			}
		}
	}
}
