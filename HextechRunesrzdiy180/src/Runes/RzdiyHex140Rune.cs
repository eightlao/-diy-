namespace HextechRunesrzdiy180;

/// <summary>敌方 140 强力护盾专用展示遗物：只用于敌方海克斯 140 的标题/图标预览（非玩家符文）。</summary>
public sealed partial class RzdiyHex140Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => false;
}
