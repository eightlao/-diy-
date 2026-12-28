using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Vfx;

namespace HextechRunesrzdiy220;

/// <summary>「勤学精进」：造成伤害，斩杀时随机升级牌组中的一张牌。移植自《杀戮尖塔》观者的 Lesson Learned。</summary>
public sealed class RzdiyLessonLearnedCard : HextechOwnerPoolTokenCard
{
	private int _upgradeOrdinal;

	public override string PortraitPath => PackAssets.CardImages + "sts1_lessonLearned_art.png";

	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(10m, ValueProp.Move)];

	public RzdiyLessonLearnedCard()
		: base(2, CardType.Attack, CardRarity.Token, TargetType.AnyEnemy, shouldShowInCardLibrary: true)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target);

		// 与原版的斩杀牌相同：在攻击前判断，攻击后能力可能已随目标死亡而移除。
		bool canTriggerFatal = cardPlay.Target.Powers.All(static power => power.ShouldOwnerDeathTriggerFatal());
		AttackCommand attack = DamageCmd.Attack(DynamicVars.Damage.BaseValue)
			.FromCard(this, cardPlay)
			.Targeting(cardPlay.Target)
			.WithHitFx("vfx/vfx_attack_slash");
		await attack.Execute(choiceContext);

		if (canTriggerFatal
			&& Owner.Creature.IsAlive
			&& attack.Results.SelectMany(static results => results).Any(static result => result.WasTargetKilled))
		{
			UpgradeRandomDeckCard();
		}
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Damage.UpgradeValueBy(3m);
	}

	private void UpgradeRandomDeckCard()
	{
		// 斩杀最后一个敌人时战斗正在收尾（IsEnding），此时 CardCmd.Upgrade 会直接返回，
		// 升级动画也会和战斗结束挤在一起。持有可用的对应海克斯时先把次数记在符文上，
		// 等奖励界面即将展示（或没有奖励的战后结算）时再按磨刀石的形式升级。
		// 融化/失效的符文不会收到战后 Hook，这种情况仍走下面的旧路径。
		if (CombatManager.Instance.IsEnding && Owner.GetRelic<RzdiyHex023Rune>() is { IsMelted: false } rune)
		{
			rune.QueuePendingUpgrade();
			return;
		}

		List<CardModel> upgradable = Owner.Deck.Cards.Where(static card => card.IsUpgradable).ToList();
		if (upgradable.Count == 0)
		{
			return;
		}

		int index = HextechStableRandom.Index(
			(RunState)Owner.RunState,
			upgradable.Count,
			"rzdiy-023-lesson-learned",
			HextechStableRandom.PlayerKey(Owner),
			_upgradeOrdinal++.ToString());
		UpgradeDeckCard(upgradable[index]);
	}

	/// <summary>
	/// 非结束阶段的常规升级直接交给 <see cref="CardCmd"/>；没有持有「勤学精进」海克斯却通过其他途径
	/// 拿到这张牌时，战末仍走旧的手动路径：记入本层历史、升级、播放升级动画。
	/// </summary>
	private static void UpgradeDeckCard(CardModel card)
	{
		if (!CombatManager.Instance.IsEnding)
		{
			CardCmd.Upgrade(card, CardPreviewStyle.EventLayout);
			return;
		}

		card.Owner.RunState.CurrentMapPointHistoryEntry?.GetEntry(card.Owner.NetId).UpgradedCards.Add(card.Id);
		card.UpgradeInternal();
		card.FinalizeUpgradeInternal();

		if (LocalContext.IsMine(card)
			&& NRun.Instance?.GlobalUi.EventCardPreviewContainer is { } container
			&& NCardUpgradeVfx.Create(card) is { } vfx)
		{
			container.AddChild(vfx);
		}
	}
}
