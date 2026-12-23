using MegaCrit.Sts2.Core.Entities.Relics;

namespace HextechRunesrzdiy180;

/// <summary>敌方海克斯「黑蜡烛」的展示遗物（实际效果在 126 钩子：牌组诅咒获得永恒）。</summary>
public sealed class RzdiyHex126EnemyRune : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Starter;

	public override string PackedIconPath => RzdiyEnemyHexShared.MainRelicImages + "blackCandleRune.png";

	protected override string PackedIconOutlinePath => PackedIconPath;

	protected override string BigIconPath => PackedIconPath;
}

/// <summary>126 黑蜡烛（敌方，银色）：你的所有诅咒获得永恒。占位 Power（效果在 RzdiyHexEternalKeyword）。</summary>
public sealed class RzdiyHex126EnemyPower : PowerModel
{
	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override bool IsVisibleInternal => false;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => Array.Empty<IHoverTip>(); // 文本严格对齐 H：不显示额外悬浮提示
}
