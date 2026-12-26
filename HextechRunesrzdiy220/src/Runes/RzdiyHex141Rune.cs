using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunesrzdiy220;

/// <summary>「砺刃」（猎人）：回合开始时，选择一张手牌，使其变为小刀+。</summary>
public sealed class RzdiyHex141Rune : PackHexRune
{
	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Shiv>(upgrade: true)
	];

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner
			|| Owner.Creature.IsDead
			|| CombatManager.Instance.IsOverOrEnding
			|| Owner.Creature.CombatState is not { } combatState
			|| PileType.Hand.GetPile(Owner).Cards.Count == 0)
		{
			return;
		}

		CardSelectorPrefs prefs = new(CardSelectorPrefs.TransformSelectionPrompt, 1);
		IEnumerable<CardModel> selected = await CardSelectCmd.FromHand(choiceContext, Owner, prefs, static card => card.IsTransformable, this);
		if (selected.FirstOrDefault() is not { } chosen)
		{
			return;
		}

		CardModel shiv = combatState.CreateCard<Shiv>(Owner);
		CardCmd.Upgrade(shiv, CardPreviewStyle.None);
		Flash();
		await CardCmd.Transform(chosen, shiv);
	}
}
