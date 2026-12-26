namespace HextechRunesrzdiy220;

/// <summary>「裂变：棱彩阶」（通用）：移除自身，随机获得八个白银海克斯。</summary>
public sealed class RzdiyHex053Rune : PackHexRune
{
	private const int GrantCount = 8;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		// 移除之后就取不到持有者，先留下来。
		Player owner = Owner;
		Flash();
		await RelicCmd.Remove(this);
		await CrossCharacterHexes.ObtainRandomAsync(
			owner,
			CrossCharacterHexes.GetSelectable(owner, HextechRarityTier.Silver),
			GrantCount,
			"rzdiy-hex053-fission");
	}
}
