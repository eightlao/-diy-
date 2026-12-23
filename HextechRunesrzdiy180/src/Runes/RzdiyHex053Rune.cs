namespace HextechRunesrzdiy180;

/// <summary>移除该符文，随机获取八个白银阶海克斯符文。</summary>
public sealed partial class RzdiyHex053Rune : RzdiyHexBatchRune
{
	private const int SilverRuneCount = 8;

	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		Player owner = Owner;
		Flash();
		await RelicCmd.Remove(this);
		List<Type> candidates = RzdiyHexCrossCharacterSupport.GetSelectableRuneTypesForRarity(owner, HextechRarityTier.Silver);
		await RzdiyHexCrossCharacterSupport.ObtainRandomRunes(owner, candidates, SilverRuneCount, "rzdiy-hex053-fission");
	}
}
