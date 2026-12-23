using MegaCrit.Sts2.Core.Entities.CardRewardAlternatives;

namespace HextechRunesrzdiy180;

/// <summary>在每回合开始时获得能量，你不能跳过卡牌选项</summary>
public sealed partial class RzdiyHex116Rune : RzdiyHexBatchRune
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

	public override bool TryModifyCardRewardAlternatives(Player player, CardReward cardReward, List<CardRewardAlternative> alternatives)
	{
		if (player != Owner)
		{
			return false;
		}

		return alternatives.RemoveAll(static alternative =>
			string.Equals(alternative.OptionId, "Skip", StringComparison.OrdinalIgnoreCase)) > 0;
	}
}
