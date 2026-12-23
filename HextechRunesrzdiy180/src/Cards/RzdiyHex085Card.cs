using MegaCrit.Sts2.Core.Models.CardPools;

namespace HextechRunesrzdiy180;

/// <summary>「发掘」：选择一张已消耗的牌放入手牌，不能选另一张发掘。移植自《杀戮尖塔》战士的 Exhume，任何角色拿到都显示战士卡框。</summary>
public sealed class RzdiyHex085Card : CardModel
{
	public override string PortraitPath => PackAssets.CardImages + "sts1_exhume_art.png";

	public override CardPoolModel Pool => ModelDb.CardPool<TokenCardPool>();

	public override CardPoolModel VisualCardPool => ModelDb.CardPool<IroncladCardPool>();

	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	public RzdiyHex085Card()
		: base(1, CardType.Skill, CardRarity.Rare, TargetType.Self, shouldShowInCardLibrary: true)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		List<CardModel> cards = Owner.PlayerCombatState?.ExhaustPile.Cards
			.Where(card => card is not RzdiyHex085Card)
			.ToList() ?? [];
		if (cards.Count == 0)
		{
			return;
		}

		CardModel? selected = await CardSelectCmd.FromChooseACardScreen(choiceContext, cards, Owner);
		if (selected != null)
		{
			await CardPileCmd.Add(selected, PileType.Hand);
		}
	}

	protected override void OnUpgrade()
	{
		EnergyCost.UpgradeBy(-1);
	}
}
