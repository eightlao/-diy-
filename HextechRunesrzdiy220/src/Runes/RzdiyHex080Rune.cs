namespace HextechRunesrzdiy220;

/// <summary>「生姜与芜菁」（通用）：你不会再被施加虚弱和脆弱。</summary>
public sealed class RzdiyHex080Rune : PackHexRune
{
	public override bool TryModifyPowerAmountReceived(PowerModel canonicalPower, Creature target, decimal amount, Creature? applier, out decimal modifiedAmount)
	{
		bool blocked = ShouldBlockPower(canonicalPower, target == Owner.Creature, amount);
		modifiedAmount = blocked ? 0m : amount;
		return blocked;
	}

	/// <summary>
	/// 只拦正向施加到持有者身上的虚弱与脆弱；解除/减层（amount &lt; 0）、力量等其它能力不拦。
	/// 人工制品等生物能力在监听顺序上先于本遗物：先被归零后本海克斯不再重复触发，人工制品照常消耗。
	/// </summary>
	internal static bool ShouldBlockPower(PowerModel canonicalPower, bool targetIsOwner, decimal amount)
	{
		return targetIsOwner && amount > 0m && canonicalPower is WeakPower or FrailPower;
	}

	public override Task AfterModifyingPowerAmountReceived(PowerModel power)
	{
		Flash([Owner.Creature]);
		return Task.CompletedTask;
	}
}
