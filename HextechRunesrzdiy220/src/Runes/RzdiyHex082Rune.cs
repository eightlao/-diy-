namespace HextechRunesrzdiy220;

/// <summary>「棱光残块」（通用，黄金）：可以获得其他角色的专属海克斯；拾起时进行两次其他角色专属黄金海克斯的二选一。</summary>
public sealed class RzdiyHex082Rune : PackHexRune
{
	private const int SelectionCount = 2;
	private const int OptionCount = 2;

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		Flash();
		for (int i = 0; i < SelectionCount && !Owner.Creature.IsDead; i++)
		{
			// 每次重新取候选，上一次选到的不会再出现。
			List<Type> candidates = CrossCharacterHexes.GetOtherCharacterExclusive(Owner, HextechRarityTier.Gold);
			if (candidates.Count == 0)
			{
				return;
			}

			List<RelicModel> options = HextechStableRandom.PickDistinct(
					candidates,
					OptionCount,
					(RunState)Owner.RunState,
					static type => ModelDb.GetId(type).Entry,
					"rzdiy-hex082-options",
					HextechStableRandom.PlayerKey(Owner),
					i.ToString())
				.Select(static type => ModelDb.GetById<RelicModel>(ModelDb.GetId(type)).ToMutable())
				.ToList();
			if (await HextechRunesApi.SelectRelicOption(Owner, options, "rzdiy-hex082-selection-" + i) is { } selected)
			{
				await RelicCmd.Obtain(selected.IsCanonical ? selected.ToMutable() : selected, Owner);
			}
		}
	}
}
