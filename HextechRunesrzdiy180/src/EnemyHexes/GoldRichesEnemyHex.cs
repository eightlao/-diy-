namespace HextechRunesrzdiy180;

/// <summary>金币灿灿（敌方）：外部敌方海克斯的占位 Power；实际扣金由 GoldRichesEnemyHexHook 的 Harmony prefix 做（含战斗外奖励）。</summary>
public sealed class GoldRichesEnemyPower : PowerModel
{
	public override PowerType Type => PowerType.Debuff;
	public override PowerStackType StackType => PowerStackType.Counter;
	protected override bool IsVisibleInternal => false;
	protected override IEnumerable<IHoverTip> ExtraHoverTips => Array.Empty<IHoverTip>(); // 文本严格对齐 H：不显示额外悬浮提示
}

[HarmonyPatch(typeof(PlayerCmd), nameof(PlayerCmd.GainGold), typeof(decimal), typeof(Player), typeof(bool))]
[PackPatch("enemy-hex.gold-riches.gold-gained", "敌方海克斯:金币灿灿")]
internal static class GoldRichesEnemyHexHook
{
	[HarmonyPrefix]
	private static void Prefix(Player player, ref decimal amount)
	{
		if (amount <= 0m || !PackEnemyHexState.IsActive(player.RunState, typeof(GoldRichesRune))) return;
		int act = Math.Clamp(player.RunState.CurrentActIndex, 0, 2);
		// 2026-12-21：数值改 25%/40%/60%（第一/二/三幕），同步 amountAct1/2/3 与 11 语 enemyDescription。
		decimal reduction = act switch
		{
			0 => 0.25m,
			1 => 0.40m,
			2 => 0.60m,
			_ => 0.25m
		};
		amount = Math.Max(0m, amount * (1m - reduction));
	}
}
