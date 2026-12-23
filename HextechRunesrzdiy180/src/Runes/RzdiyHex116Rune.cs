using MegaCrit.Sts2.Core.Entities.CardRewardAlternatives;

namespace HextechRunesrzdiy180;

/// <summary>「贪婪戒指」（通用）：能量上限增加 1 点；你不能跳过卡牌奖励。</summary>
public sealed class RzdiyHex116Rune : PackHexRune
{
	private const string SkipOptionId = "Skip";

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new EnergyVar(1)
	];

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return player == Owner ? amount + DynamicVars.Energy.BaseValue : amount;
	}

	public override bool TryModifyCardRewardAlternatives(Player player, CardReward cardReward, List<CardRewardAlternative> alternatives)
	{
		return player == Owner
			&& alternatives.RemoveAll(static alternative => string.Equals(alternative.OptionId, SkipOptionId, StringComparison.OrdinalIgnoreCase)) > 0;
	}
}
