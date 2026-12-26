using MegaCrit.Sts2.Core.Saves;

namespace HextechRunesrzdiy220;

internal static class PackSave
{
	/// <summary>立即保存本局。</summary>
	/// <remarks>
	/// 当前房间是已完成的事件时必须一并传入，否则读档会把它当成新事件重开。口径与本体选定海克斯后的存档一致。
	/// </remarks>
	internal static async Task SaveRunAsync(RunState runState)
	{
		if (RunManager.Instance.NetService.Type == NetGameType.Replay)
		{
			return;
		}

		AbstractRoom? preFinishedRoom = runState.CurrentRoom is EventRoom { IsPreFinished: true } finished ? finished : null;
		await SaveManager.Instance.SaveRun(preFinishedRoom, saveProgress: false);
	}
}
