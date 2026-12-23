namespace HextechRunesrzdiy180;

/// <summary>你现在可以获得其他角色的专属海克斯，立即进行三次随机品阶的海克斯选择</summary>
public sealed partial class RzdiyHex083Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		Flash();
		HextechRarityTier[] rarities = Enum.GetValues<HextechRarityTier>();
		for (int i = 0; i < 3; i++)
		{
			if (Owner.Creature.IsDead)
			{
				break;
			}

			HextechRarityTier rarity = rarities[HextechStableRandom.Index(
				(RunState)Owner.RunState,
				rarities.Length,
				"rzdiy-hex083-rarity",
				HextechStableRandom.PlayerKey(Owner),
				i.ToString())];
			List<RelicModel> options = RzdiyHexCrossCharacterSupport.BuildSelectionOptions(Owner, rarity);
			if (options.Count == 0)
			{
				continue;
			}

			RelicModel? selected = await HextechRunesApi.SelectRelicOption(Owner, options, "rzdiy-hex083-selection-" + i);
			if (selected == null)
			{
				continue;
			}

			RelicModel toObtain = selected.IsCanonical ? selected.ToMutable() : selected;
			await RelicCmd.Obtain(toObtain, Owner);
		}
	}
}
