using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.CardPools;

namespace HextechRunesrzdiy180;

/// <summary>「发掘」：选择一张已消耗的牌放入手牌，不能选另一张发掘。移植自《杀戮尖塔》战士的 Exhume，任何角色拿到都显示战士卡框。</summary>
public sealed class RzdiyHex085Card : CardModel
{
	private static readonly LocString SelectExhaustPrompt = new("card_selection", "RZDIY_HEX085_PICK_EXHAUST");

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
		// 不用 FromChooseACardScreen：它只支持 3 张以内（消耗牌堆多一点就直接抛 ArgumentException），
		// 且联机按「列表下标」回传选择，两端牌序不一致会选错牌。改用 FromCombatPile：网格选牌支持任意张数、
		// 带过滤条件，联机按卡牌本身同步，与其它战斗牌堆选牌走同一条选择器/覆层路径。
		if (Owner.PlayerCombatState is not { ExhaustPile: { } exhaustPile }
			|| Owner.Creature.IsDead
			|| CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}

		if (!exhaustPile.Cards.Any(static card => card is not RzdiyHex085Card))
		{
			// 消耗牌堆里只剩「发掘」自己（不能选另一张发掘）：没有可选目标，不弹空选牌界面。
			return;
		}

		CardModel? selected = (await CardSelectCmd.FromCombatPile(
				choiceContext,
				exhaustPile,
				Owner,
				new CardSelectorPrefs(SelectExhaustPrompt, 1),
				static card => card is not RzdiyHex085Card))
			.FirstOrDefault(card => card is not RzdiyHex085Card && card.Pile == exhaustPile);
		if (selected == null)
		{
			return;
		}

		await CardPileCmd.Add(selected, PileType.Hand);
	}

	protected override void OnUpgrade()
	{
		EnergyCost.UpgradeBy(-1);
	}
}
