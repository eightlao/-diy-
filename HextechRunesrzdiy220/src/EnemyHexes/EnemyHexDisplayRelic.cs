using MegaCrit.Sts2.Core.Entities.Relics;

namespace HextechRunesrzdiy220;

/// <summary>没有对应玩家海克斯的敌方海克斯，用专门的遗物提供名称、描述和图标；它不会被任何人获得。</summary>
public abstract class EnemyHexDisplayRelic : RelicModel
{
	/// <summary>本体遗物图标目录下的文件名。</summary>
	protected abstract string IconFileName { get; }

	public override RelicRarity Rarity => RelicRarity.Starter;

	public override string PackedIconPath => $"res://HextechRunes/images/relics/{IconFileName}";

	protected override string PackedIconOutlinePath => PackedIconPath;

	protected override string BigIconPath => PackedIconPath;
}
