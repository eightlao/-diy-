namespace HextechRunesrzdiy220;

/// <summary>「死亡证明」（通用）：移除自身，从本局能选到的全部海克斯里选一个获得。</summary>
public sealed class RzdiyHex010Rune : PackHexRune
{
	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		// 移除之后就取不到持有者，先留下来。
		Player owner = Owner;
		List<HexPickerScreen.Page> pages = HexPickerScreen.BuildPages(owner);
		if (pages.Count == 0)
		{
			return;
		}

		Flash();
		await RelicCmd.Remove(this);
		if (await HexPickerScreen.PickAsync(owner, pages) is { } picked)
		{
			await RelicCmd.Obtain(picked, owner);
		}
	}
}
