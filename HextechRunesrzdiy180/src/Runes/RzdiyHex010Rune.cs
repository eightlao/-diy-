namespace HextechRunesrzdiy180;

/// <summary>移除该海克斯，挑选一个本局游戏解锁的海克斯并获得（棱彩一页、黄金一页、白银一页）</summary>
public sealed partial class RzdiyHex010Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Player owner = Owner;
		RunState runState = (RunState)owner.RunState;
		IReadOnlyList<RzdiyHex010SelectionBridge.RzdiyHex010RarityPage> pages = RzdiyHex010SelectionBridge.BuildRarityPages(owner, runState);
		List<RelicModel> options = pages.SelectMany(static page => page.Options).ToList();
		if (pages.Count == 0 || options.Count == 0)
		{
			HextechRunesrzdiy180.PackLog.Warn("RzdiyHex010", "No selectable rune pool for three-page selection; effect skipped.");
			return;
		}

		Flash();
		await RelicCmd.Remove(this);
		try
		{
			// 死亡证明新效果：移除自身，打开棱彩/黄金/白银三页自选，选 1 个本局解锁的海克斯并获得。
			RelicModel? selected = await RzdiyHex010SelectionBridge.SelectPrismaticRuneAsync(owner, runState, options, pages);
			if (selected != null)
			{
				await RelicCmd.Obtain(selected, owner);
			}
		}
		catch (Exception ex)
		{
			HextechRunesrzdiy180.PackLog.Warn("RzdiyHex010", $"Three-page selection failed: {ex.GetType().Name}: {ex.Message}");
		}
	}
}
