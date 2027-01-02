namespace HextechRunesrzdiy220;

/// <summary>「机械降神」：抽到时消耗，并将奇迹加入手牌。移植自《杀戮尖塔》观者的 Deus Ex Machina。</summary>
public sealed class DeusExMachinaCard : RzdiyOwnerPoolTokenCard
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
		// 只在确实抽进手牌时触发；先消耗自身再生成奇迹。
		// 旧顺序先加奇迹、后消耗：机械降神自己仍占一个手牌位，手牌已有 8～9 张时，原版 Add 会把放不下的奇迹改投弃牌堆。
		// 先消耗可腾出这个位置：若消耗本身没有触发其它补牌/抽牌把空位填满，抽到后手牌 ≤9 张即可让两张奇迹都进手牌；
		// 抽到后已满 10 张时仍按原版手牌上限溢出 1 张。该路径不依赖快速 SL / 皮皮倒带；外部重载与回放只会重新走正常抽牌。
		if (card != this
			|| Pile?.Type != PileType.Hand
			|| Owner.Creature.IsDead
			|| Owner.Creature.CombatState is not { } combatState)
		{
			return;
		}

		CardPileAddResult? exhaustResult = await CardCmd.Exhaust(choiceContext, this);
		if (exhaustResult is not { success: true } || Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}

		List<CardModel> miracles = [];
		for (int i = 0; i < DynamicVars.Cards.IntValue; i++)
		{
			miracles.Add(combatState.CreateCard<MiracleCard>(Owner));
		}

		IReadOnlyList<CardPileAddResult> added = await HextechCardGeneration.AddGeneratedCardsToCombat(miracles, PileType.Hand, addedByPlayer: true);
		int sentToDiscard = added.Count(static result => result.success && result.cardAdded.Pile?.Type == PileType.Discard);
		if (sentToDiscard > 0)
		{
			PackLog.Info("DeusExMachina", $"Exhausted self first, but hand still reached the {CardPile.MaxCardsInHand}-card limit; {sentToDiscard}/{miracles.Count} Miracle(s) were moved to the discard pile by the vanilla hand-full rule.");
		}
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Cards.UpgradeValueBy(1m);
	}
}
