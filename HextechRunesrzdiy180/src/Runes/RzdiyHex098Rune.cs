namespace HextechRunesrzdiy180;

/// <summary>你的中毒改为3倍灾厄</summary>
public sealed partial class RzdiyHex098Rune : RzdiyHexBatchRune
{
	private readonly List<(Creature Target, decimal Amount)> _pendingPoisonConversions = [];

	protected override bool IsRoleAllowed(Player player) => IsSilentPlayer(player);

	// 在"中毒的数值被接收前"截住：把这次中毒改成 0，再在修改后钩子里立刻对同一目标施加 3 倍灾厄。
	// 这样敌人从头到尾不会真的获得这次中毒，也不会有中毒跳伤/减层，等价于把"你的中毒"替换成"3 倍灾厄"。
	public override bool TryModifyPowerAmountReceived(PowerModel canonicalPower, Creature target, decimal amount, Creature? applier, out decimal modifiedAmount)
	{
		modifiedAmount = amount;
		if (RzdiyHex097098Compatibility.IsConverting)
		{
			return false;
		}
		if (Owner.Creature.IsDead
			|| canonicalPower is not PoisonPower
			|| target.Side != CombatSide.Enemy
			|| target.IsDead
			|| applier != Owner.Creature
			|| amount <= 0m)
		{
			return false;
		}

		_pendingPoisonConversions.Add((target, amount));
		modifiedAmount = 0m;
		return true;
	}

	public override async Task AfterModifyingPowerAmountReceived(PowerModel power)
	{
		if (power is not PoisonPower || _pendingPoisonConversions.Count == 0)
		{
			return;
		}

		(Creature Target, decimal Amount) pending = _pendingPoisonConversions[^1];
		_pendingPoisonConversions.RemoveAt(_pendingPoisonConversions.Count - 1);
		if (pending.Target.IsDead)
		{
			return;
		}

		Flash([pending.Target]);
		using (RzdiyHex097098Compatibility.BeginConversion())
		{
			await PowerCmd.Apply<DoomPower>(null, pending.Target, pending.Amount * 3m, Owner.Creature, null);
		}
	}
}
