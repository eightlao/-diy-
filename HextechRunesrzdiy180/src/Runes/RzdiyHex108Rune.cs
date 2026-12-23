namespace HextechRunesrzdiy180;

/// <summary>「命运占卜」（通用）：每场战斗开始时，随机将一张未升级的塔罗牌加入手牌，并让它保留。</summary>
public sealed class RzdiyHex108Rune : PackHexRune
{
	// 按“本场是否给过”判断，而不是第一回合：战斗中途拾起时，下个回合开始仍会给一张。
	private bool _grantedThisCombat;

	public override Task BeforeCombatStart()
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

		List<CardModel> pool = TarotCards.All.Where(card => card.IsAllowedInRun(Owner.RunState)).ToList();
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
