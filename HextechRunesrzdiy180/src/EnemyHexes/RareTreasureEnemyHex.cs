using Godot;
using MegaCrit.Sts2.Core.Hooks;

namespace HextechRunesrzdiy180;

/// <summary>稀世珍宝（敌方）的占位 Power；实际“第 1/2/2 个宝箱为空”由 RareTreasureEnemyHexHook 的 Hook postfix 做。</summary>
public sealed class RareTreasureEnemyPower : PowerModel
{
	public override PowerType Type => PowerType.Debuff;
	public override PowerStackType StackType => PowerStackType.Counter;
	protected override bool IsVisibleInternal => false;
	protected override IEnumerable<IHoverTip> ExtraHoverTips => Array.Empty<IHoverTip>(); // 文本严格对齐 H：不显示额外悬浮提示
}

[HarmonyPatch(typeof(Hook), nameof(Hook.ShouldGenerateTreasure))]
[PackPatch("enemy-hex.rare-treasure.first-empty", "敌方海克斯:稀世珍宝")]
internal static class RareTreasureEnemyHexHook
{
	[HarmonyPostfix]
	private static void Postfix(IRunState runState, Player player, ref bool __result)
	{
		if (!__result || !PackEnemyHexState.IsActive(runState, typeof(RareTreasureRune))) return;
		int act = runState.CurrentActIndex;
		if (act < 0 || act >= runState.MapPointHistory.Count) return;
		int treasureRooms = runState.MapPointHistory[act].Count(static entry => entry.HasRoomOfType(RoomType.Treasure));
		// 2026-12-21：第一/二/三幕分别让第 1/2/2 个宝箱为空（不是每幕都只空第一个）。
		int emptyChestCount = act switch
		{
			0 => 1,
			1 => 2,
			2 => 2,
			_ => 2
		};
		if (treasureRooms > 0 && treasureRooms <= emptyChestCount) __result = false;
	}
}
