using MegaCrit.Sts2.Core.Entities.RestSite;

namespace HextechRunesrzdiy220;

/// <summary>「融合之锤」（通用）：每回合多 1 点能量；休息处不能锻造。</summary>
public sealed class RzdiyHex113Rune : PackHexRune
{
	private const string RemovedOptionId = "SMITH";

	protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(1)];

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

		List<RestSiteOption> removed = options.Where(static option => option.OptionId == RemovedOptionId).ToList();
		removed.ForEach(option => options.Remove(option));
		return removed.Count > 0;
	}
}
