namespace HextechRunesrzdiy220;

/// <summary>「分裂银币」（通用）：拾起时，获得等同于当前金币数的金币。</summary>
public sealed class RzdiyHex078Rune : PackHexRune
{
	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		if (Owner.Creature.IsAlive && Owner.Gold > 0)
		{
			Flash();
			await PlayerCmd.GainGold(Owner.Gold, Owner);
		}
	}
}
