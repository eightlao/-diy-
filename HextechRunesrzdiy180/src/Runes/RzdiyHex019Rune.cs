namespace HextechRunesrzdiy180;

/// <summary>每当你摸到诅咒时获得12格挡</summary>
public sealed partial class RzdiyHex019Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	public override async Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
	{
		if (card.Owner != Owner || card.Type != CardType.Curse || Owner.Creature.IsDead || Owner.Creature.CombatState == null)
		{
			return;
		}

		Flash();
		await CreatureCmd.GainBlock(Owner.Creature, 12m, ValueProp.Unpowered, null);
	}
}
