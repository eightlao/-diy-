namespace HextechRunesrzdiy220;

/// <summary>「升级：刀刃陷阱」（猎人）：拾起时获得一张刀刃陷阱。你的刀刃陷阱耗能减少 1；你每打出三张小刀，将一张新的刀刃陷阱加入手牌。</summary>
public sealed class RzdiyHex143Rune : CardUpgradeRuneBase<KnifeTrap>
{
	private const int ShivsPerTrap = 3;

	private int _trapsThisCombat;

	protected override bool IsAvailableForCharacter(Player player) => PackHexRune.IsCharacterAllowed(GetType(), player);

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<KnifeTrap>(),
		HoverTipFactory.FromCard<Shiv>()
	];

	public override async Task AfterObtained()
	{
		await base.AfterObtained();
		Flash();
	}

	public override Task BeforeCombatStart()
	{
		_trapsThisCombat = 0;
		return Task.CompletedTask;
	}

	public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
	{
		if (card.Owner != Owner || card is not KnifeTrap || originalCost <= 0m)
		{
			modifiedCost = originalCost;
			return false;
		}

		modifiedCost = Math.Max(0m, originalCost - 1m);
		return true;
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Card.Owner != Owner || !cardPlay.Card.Tags.Contains(CardTag.Shiv))
		{
			return;
		}

		int earned = CardHistory.CountShivsPlayed(Owner) / ShivsPerTrap;
		while (_trapsThisCombat < earned)
		{
			if (Owner.Creature.IsDead || Owner.Creature.CombatState is not { } combatState)
			{
				return;
			}

			_trapsThisCombat++;
			await HextechCardGeneration.AddGeneratedCardToCombat(combatState.CreateCard<KnifeTrap>(Owner), PileType.Hand, addedByPlayer: true);
			Flash();
		}
	}
}
