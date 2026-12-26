namespace HextechRunesrzdiy220;

/// <summary>「点穴」的「印记」：每当你打出「点穴」时，失去等同于其层数的生命。</summary>
public sealed class RzdiyMarkPower : PowerModel
{
	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;
}
