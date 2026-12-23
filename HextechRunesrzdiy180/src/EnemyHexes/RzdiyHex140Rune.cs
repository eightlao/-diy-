namespace HextechRunesrzdiy180;

/// <summary>敌方「强力护盾」的展示遗物：只提供名称、描述和图标，不会被任何人获得。</summary>
/// <remarks>类名就是敌方海克斯的配置 ID，不能改。它带自己的图标，因此沿用本体遗物基类，而不是 <see cref="EnemyHexDisplayRelic"/>。</remarks>
public sealed class RzdiyHex140Rune : HextechRelicBase
{
	public override bool IsAvailableForPlayer(Player player) => false;
}
