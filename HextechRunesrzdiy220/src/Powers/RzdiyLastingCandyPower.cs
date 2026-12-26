namespace HextechRunesrzdiy220;

/// <summary>「尖端发明家」让吃不完的糖提前就绪时给予，只用来提示；额外的能力牌仍由遗物自己发放。</summary>
public sealed class RzdiyLastingCandyPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;
}
