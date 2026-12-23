namespace HextechRunesrzdiy180;

/// <summary>战斗开始时，随机将一张未升级的塔罗牌置入手牌，这章牌带有保留</summary>
public sealed partial class RzdiyHex108Rune : RzdiyHexBatchRune
{
	private bool _grantedThisCombat;

	protected override bool IsRoleAllowed(Player player) => true;

	public override Task BeforeCombatStart()
	{
		_grantedThisCombat = false;
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_grantedThisCombat = false;
		return Task.CompletedTask;
	}

	public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, HextechCombatState combatState)
	{
		if (player != Owner || Owner.Creature.IsDead || _grantedThisCombat)
		{
			return;
		}

		List<CardModel> pool = TarotCards.All
			.Where(card => card.IsAllowedInRun(Owner.RunState) && !card.IsUpgraded)
			.ToList();
		if (pool.Count == 0)
		{
			return;
		}

		_grantedThisCombat = true;
		CardModel canonical = HextechStableRandom.Pick(
			pool,
			(RunState)Owner.RunState,
			HextechStableRandom.CardKey,
			"rdiy-108-tarot",
			HextechStableRandom.PlayerKey(Owner));
		CardModel card = combatState.CreateCard(canonical, Owner);
		card.AddKeyword(CardKeyword.Retain);
		Flash();
		await HextechCardGeneration.AddGeneratedCardToCombat(card, PileType.Hand, addedByPlayer: true);
	}
}
