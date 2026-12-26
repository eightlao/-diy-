namespace HextechRunesrzdiy220;

/// <summary>「机械降神」：抽到时消耗，并将奇迹加入手牌。移植自《杀戮尖塔》观者的 Deus Ex Machina。</summary>
public sealed class DeusExMachinaCard : HextechOwnerPoolTokenCard
{
	public override string PortraitPath => PackAssets.CardImages + "sts1_deusExMachina_art.png";

	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Unplayable, CardKeyword.Exhaust];

	protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2)];

	public DeusExMachinaCard()
		: base(-1, CardType.Skill, CardRarity.Token, TargetType.None, shouldShowInCardLibrary: true)
	{
	}

	public override async Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
	{
		if (card != this || Owner.Creature.IsDead || Owner.Creature.CombatState is not { } combatState)
		{
			return;
		}

		List<CardModel> miracles = [];
		for (int i = 0; i < DynamicVars.Cards.IntValue; i++)
		{
			miracles.Add(combatState.CreateCard<MiracleCard>(Owner));
		}

		await HextechCardGeneration.AddGeneratedCardsToCombat(miracles, PileType.Hand, addedByPlayer: true);
		await CardCmd.Exhaust(choiceContext, this);
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Cards.UpgradeValueBy(1m);
	}
}
