namespace HextechRunesrzdiy180;

/// <summary>你现在可以获得其他角色的专属海克斯，进行两次同品级（金）其他角色专属的海克斯二选一</summary>
public sealed partial class RzdiyHex082Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override bool HasUponPickupEffect => true;

	// 2026-12-22 round132：由「立即随机获得 2 个」改为「两次同品级其他角色专属海克斯二选一」。
	// 每次从当前可用的金品级其他角色专属海克斯里，用稳定随机抽 2 个作二选一；选 1 个 Obtained 后，
	// 第二次候选会经 GetOtherCharacterExclusiveTypes 自动排除已拥有——保证两轮不会重复、仍同品级。
	public override async Task AfterObtained()
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		Flash();
		for (int round = 0; round < 2; round++)
		{
			if (Owner.Creature.IsDead)
			{
				break;
			}

			List<Type> candidates = RzdiyHexCrossCharacterSupport.GetOtherCharacterExclusiveTypes(Owner, HextechRarityTier.Gold);
			if (candidates.Count == 0)
			{
				break;
			}

			List<Type> picked = HextechStableRandom.PickDistinct(
				candidates,
				Math.Min(2, candidates.Count),
				(RunState)Owner.RunState,
				static type => ModelDb.GetId(type).Entry,
				"rzdiy-hex082-options",
				HextechStableRandom.PlayerKey(Owner),
				round.ToString());
			List<RelicModel> options = picked.Select(static type => ModelDb.GetById<RelicModel>(ModelDb.GetId(type)).ToMutable()).ToList();
			if (options.Count == 0)
			{
				break;
			}

			RelicModel? selected = await HextechRunesApi.SelectRelicOption(Owner, options, "rzdiy-hex082-selection-" + round);
			if (selected == null)
			{
				continue;
			}

			RelicModel toObtain = selected.IsCanonical ? selected.ToMutable() : selected;
			await RelicCmd.Obtain(toObtain, Owner);
		}
	}
}
