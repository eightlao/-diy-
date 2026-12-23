using MegaCrit.Sts2.Core.Entities.RestSite;

namespace HextechRunesrzdiy180;

/// <summary>在每回合开始时获得能量，你无法在休息处锻造升级卡牌</summary>
public sealed partial class RzdiyHex113Rune : RzdiyHexBatchRune
{
	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new EnergyVar(1)
	];

	protected override bool IsRoleAllowed(Player player) => true;

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return player == Owner ? amount + DynamicVars.Energy.BaseValue : amount;
	}

	public override bool TryModifyRestSiteOptions(Player player, ICollection<RestSiteOption> options)
	{
		if (player != Owner)
		{
			return false;
		}

		int removed = 0;
		foreach (RestSiteOption option in options.Where(static o => o.OptionId == "SMITH").ToList())
		{
			if (options.Remove(option))
			{
				removed++;
			}
		}

		return removed > 0;
	}
}
