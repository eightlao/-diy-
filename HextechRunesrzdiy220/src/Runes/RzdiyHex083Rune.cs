namespace HextechRunesrzdiy220;

/// <summary>「多彩结晶」（通用，棱彩）：可以获得其他角色的专属海克斯；拾起时进行三次随机稀有度的海克斯选择。</summary>
public sealed class RzdiyHex083Rune : PackHexRune
{
	private const int SelectionCount = 3;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		Flash();
		HextechRarityTier[] rarities = Enum.GetValues<HextechRarityTier>();
		for (int i = 0; i < SelectionCount && !Owner.Creature.IsDead; i++)
		{
			HextechRarityTier rarity = rarities[HextechStableRandom.Index(
				(RunState)Owner.RunState,
				rarities.Length,
				"rzdiy-hex083-rarity",
				HextechStableRandom.PlayerKey(Owner),
				i.ToString())];
			List<RelicModel> options = CrossCharacterHexes.RollSelectionOptions(Owner, rarity);
			if (options.Count > 0
				&& await HextechRunesApi.SelectRelicOption(Owner, options, "rzdiy-hex083-selection-" + i) is { } selected)
			{
				await RelicCmd.Obtain(selected.IsCanonical ? selected.ToMutable() : selected, Owner);
			}
		}
	}
}
