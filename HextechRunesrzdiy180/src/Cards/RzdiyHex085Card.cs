using MegaCrit.Sts2.Core.Models.CardPools;

namespace HextechRunesrzdiy180;

/// <summary>
/// 发掘（RzdiyHex085Rune「获得一张发掘」）：一比一复刻《杀戮尖塔 1》铁甲战士稀有技能 Exhume。
/// 1 费技能：选择一张已消耗的牌，将其放入手牌；消耗。升级后耗能变为 0。不能选另一张「发掘」。
/// 卡图为 wiki.gg 的塔一 Exhume 官方卡面 sts1_exhume_art.png；本地化键按 ModelId 规则为 RZDIY_HEX085_CARD。
/// 本体进 TokenCardPool（由 lead 注册）；VisualCardPool 用 IroncladCardPool，保持塔一铁甲战士的红色身份。
/// </summary>
public sealed class RzdiyHex085Card : CardModel
{
	public override string PortraitPath => "res://HextechRunesrzdiy180/images/cards/sts1_exhume_art.png";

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
