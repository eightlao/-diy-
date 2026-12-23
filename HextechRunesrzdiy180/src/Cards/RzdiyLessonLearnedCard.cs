using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunesrzdiy180;

/// <summary>
/// 023「勤学精进」：STS1 观者 Lesson Learned 的 1:1 移植。
/// 2 费攻击：造成 10 点伤害（升级 13）。若击杀敌人，升级你牌组中的一张随机牌。消耗。
/// </summary>
public sealed class RzdiyLessonLearnedCard : HextechOwnerPoolTokenCard
{
	private const string LessonLearnedPortraitPath = "res://HextechRunesrzdiy180/images/cards/sts1_lessonLearned_art.png";

	private int _upgradeOrdinal;

	public override string PortraitPath => LessonLearnedPortraitPath;

	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DamageVar(10m, ValueProp.Move)
	];

	public RzdiyLessonLearnedCard()
		: base(2, CardType.Attack, CardRarity.Token, TargetType.AnyEnemy, shouldShowInCardLibrary: true)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");
		// 与原版 Feed/HandOfGreed 同口径：目标身上必须没有阻止“击杀触发”的 Power。
		bool shouldTriggerFatal = cardPlay.Target.Powers.All(static power => power.ShouldOwnerDeathTriggerFatal());
		AttackCommand attack = DamageCmd.Attack(DynamicVars.Damage.BaseValue)
			.FromCard(this, cardPlay)
			.Targeting(cardPlay.Target)
			.WithHitFx("vfx/vfx_attack_slash");
		await attack.Execute(choiceContext);

		bool fatal = attack.Results
			.SelectMany(static results => results)
			.Any(static result => result.WasTargetKilled);
		if (shouldTriggerFatal && fatal)
		{
			await UpgradeRandomDeckCardAsync();
		}
	}

	private async Task UpgradeRandomDeckCardAsync()
	{
		if (Owner == null || Owner.Creature.IsDead)
		{
			return;
		}

		List<CardModel> upgradable = Owner.Deck.Cards
			.Where(static card => card.IsUpgradable)
			.ToList();
		if (upgradable.Count == 0)
		{
			return;
		}

		int ordinal = _upgradeOrdinal++;
		int index = HextechStableRandom.Index(
			(RunState)Owner.RunState,
			upgradable.Count,
			"rzdiy-023-lesson-learned",
			HextechStableRandom.PlayerKey(Owner),
			ordinal.ToString());
		CardModel chosen = upgradable[index];
		ApplyUpgrade(chosen);
	}

	/// <summary>
	/// CardCmd.Upgrade 在 CombatManager.IsEnding（例如斩杀最后一个敌人）时会直接 return，导致“斩杀升级”在收尾一击失效。
	/// 这里镜像它的无动画路径：记入 UpgradedCards 历史、UpgradeInternal + FinalizeUpgradeInternal；正常战斗仍走原版 CardCmd.Upgrade。
	/// 两条路径都用原版事件的随机升级展示（CardPreviewStyle.EventLayout 的 NCardUpgradeVfx），让升级结果原地亮一下。
	/// </summary>
	private static void ApplyUpgrade(CardModel card)
	{
		if (!CombatManager.Instance.IsEnding)
		{
			CardCmd.Upgrade(card, CardPreviewStyle.EventLayout);
			return;
		}

		CardPile? pile = card.Pile;
		if (pile != null && pile.Type == PileType.Deck)
		{
			card.Owner.RunState.CurrentMapPointHistoryEntry?.GetEntry(card.Owner.NetId).UpgradedCards.Add(card.Id);
		}

		card.UpgradeInternal();
		card.FinalizeUpgradeInternal();
		ShowEventUpgradeVfx(card);
	}

	/// <summary>
	/// 与 CardCmd.Upgrade(EventLayout) 同一段原版表现：NCardUpgradeVfx 放进 EventCardPreviewContainer。
	/// 仅用于 IsEnding 时被原版 CardCmd 的早退挡掉的那张已升级牌。
	/// </summary>
	private static void ShowEventUpgradeVfx(CardModel card)
	{
		if (card.Pile is not { Type: PileType.Deck })
		{
			return;
		}

		MegaCrit.Sts2.Core.Nodes.Vfx.NCardUpgradeVfx? vfx = MegaCrit.Sts2.Core.Nodes.Vfx.NCardUpgradeVfx.Create(card);
		Godot.Control? container = MegaCrit.Sts2.Core.Nodes.NRun.Instance?.GlobalUi?.EventCardPreviewContainer;
		if (vfx != null && container != null)
		{
			container.AddChild(vfx);
		}
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Damage.UpgradeValueBy(3m);
	}
}
