using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunesrzdiy180;

/// <summary>回合开始时，选择一张手牌，其变化为小刀+</summary>
public sealed partial class RzdiyHex141Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Shiv>(upgrade: true)
	];
	protected override bool IsRoleAllowed(Player player) => IsSilentPlayer(player);

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner
			|| Owner.Creature.IsDead
			|| CombatManager.Instance.IsOverOrEnding
			|| Owner.Creature.CombatState is not HextechCombatState combatState
			|| PileType.Hand.GetPile(Owner).Cards.Count == 0)
		{
			return;
		}

		IEnumerable<CardModel> selected = await CardSelectCmd.FromHand(
			choiceContext,
			Owner,
			new CardSelectorPrefs(CardSelectorPrefs.TransformSelectionPrompt, 1),
			static card => card.IsTransformable,
			this);
		CardModel? chosen = selected.FirstOrDefault();
		if (chosen == null)
		{
			return;
		}

		CardModel shiv = combatState.CreateCard<Shiv>(Owner);
		CardCmd.Upgrade(shiv, CardPreviewStyle.None);
		Flash();
		await CardCmd.Transform(chosen, shiv);
	}
}
