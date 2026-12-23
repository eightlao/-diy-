namespace HextechRunesrzdiy180;

/// <summary>「诅咒屏障」（通用）：每抽到一张诅咒牌，获得 12 点格挡。</summary>
public sealed class RzdiyHex019Rune : PackHexRune
{
	private const decimal BlockPerCurse = 12m;

	public override async Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
	{
		if (card.Owner != Owner || card.Type != CardType.Curse || Owner.Creature.IsDead)
		{
			return;
		}

		Flash();
		await CreatureCmd.GainBlock(Owner.Creature, BlockPerCurse, ValueProp.Unpowered, null);
	}
}
