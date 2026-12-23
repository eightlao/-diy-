namespace HextechRunesrzdiy180;

/// <summary>你的刀刃陷阱能耗减一，每当你打出三张小刀，无论何处，将刀刃陷阱置入你的手牌（小刀通“小刀”，“小刀+），获得一张刀刃陷阱</summary>
public sealed partial class RzdiyHex143Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<KnifeTrap>(),
		HoverTipFactory.FromCard<Shiv>()
	];
	private const int ShivsPerTrap = 3;
	private int _countedTraps;

	public override bool HasUponPickupEffect => true;

	protected override bool IsRoleAllowed(Player player) => IsSilentPlayer(player);

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<KnifeTrap>(1);
	}

	public override Task BeforeCombatStart()
	{
		_countedTraps = 0;
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_countedTraps = 0;
		return Task.CompletedTask;
	}

	public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
	{
		modifiedCost = originalCost;
		if (card.Owner != Owner || card is not KnifeTrap || originalCost <= 0m)
		{
			return false;
		}

		modifiedCost = Math.Max(0m, originalCost - 1m);
		return modifiedCost != originalCost;
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (Owner.Creature.IsDead
			|| cardPlay.Card.Owner != Owner
			|| !HextechKnifeHelper.IsShivLike(cardPlay.Card, Owner)
			|| Owner.Creature.CombatState is not HextechCombatState combatState)
		{
			return;
		}

		int playedShivs = HextechCombatHistoryHelper.CountOwnedCardsPlayed(Owner, card => HextechKnifeHelper.IsShivLike(card, Owner));
		int earnedTraps = playedShivs / ShivsPerTrap;
		int gained = earnedTraps - _countedTraps;
		if (gained <= 0)
		{
			return;
		}

		_countedTraps = earnedTraps;
		for (int i = 0; i < gained; i++)
		{
			CardModel trap = combatState.CreateCard<KnifeTrap>(Owner);
			await HextechCardGeneration.AddGeneratedCardToCombat(trap, PileType.Hand, addedByPlayer: true);
			Flash();
		}
	}
}
