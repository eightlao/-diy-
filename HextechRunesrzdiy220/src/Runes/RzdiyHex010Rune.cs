using MegaCrit.Sts2.Core.Rooms;

namespace HextechRunesrzdiy220;

/// <summary>「死亡证明」（通用）：移除自身，从本局能选到的全部海克斯里选一个获得。</summary>
/// <remarks>
/// 持久化与兼容（round235）：
/// 1) 先完成选择再移除自己；取消/无选择时保留 010，不再出现“010 没了、替代海克斯也没拿到”。
/// 2) 在本幕海克斯选择中（三选一/自选/联机选择）选到 010 时，上游会在 Obtain 前先把 selected=010 记入
///    ChoiceHistory；010 实际发放的是 B。发完 B 后把这条固定记录改为 selected=B（并把 B 加入 options），
///    保证读档恢复/选择日志认到实际持有的 B，不会把本幕当未决而重开选择或重发 010。
/// 3) 先古事件已完成（EventRoom.IsPreFinished）时立即存档：原版 Save&Quit 不存档，Neow/事件中经 GM 或
///    其它效果拿到 010 后选完 B 若马上重启，会回滚到发 010 之前。这里只在已完成的先古事件房补一次安全存档
///    （与上游 PersistActSelection 同口径；不在普通事件/战斗/宝箱/商店/休息处内强存，避免重开或污染历史）。
/// 4) 在幕选择流程内不提前存档，由上游在 SetStageResolved 后统一 PersistActSelection。
/// </remarks>
public sealed class RzdiyHex010Rune : PackHexRune
{
	private const string LogTag = "DeathCertificate";

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		// 选择期间先保留 010，避免玩家取消/无候选时把 010 白白移除。
		Player owner = Owner;
		RunState runState = (RunState)owner.RunState;
		List<HexPickerScreen.Page> pages = HexPickerScreen.BuildPages(owner);
		if (pages.Count == 0)
		{
			return;
		}

		Flash();
		RelicModel? picked = await HexPickerScreen.PickAsync(owner, pages);
		if (picked == null)
		{
			PackLog.Info(LogTag, "picker returned no hex; keeping 010 so it is not lost");
			return;
		}

		string pickedEntry = ModelDb.GetId(picked.GetType()).Entry;
		await RelicCmd.Remove(this);
		await RelicCmd.Obtain(picked, owner);

		// 三选一/自选里：把上游固定的 selected=010 记录改成实际获得的 B。
		HextechInternals.TryRewriteDeathCertificateChoice(runState, owner, pickedEntry);

		// 已完成的先古事件（Neow 等）不会再自动存档；补一次安全存档，重启后 B 仍在。
		if (runState.CurrentRoom is EventRoom { IsPreFinished: true } && ReferenceEquals(RunManager.Instance.DebugOnlyGetState(), runState))
		{
			try
			{
				await PackSave.SaveRunAsync(runState);
				PackLog.Info(LogTag, $"saved after granting {pickedEntry} in pre-finished event room");
			}
			catch (Exception ex)
			{
				PackLog.Warn(LogTag, $"save after granting {pickedEntry} failed: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}
}
