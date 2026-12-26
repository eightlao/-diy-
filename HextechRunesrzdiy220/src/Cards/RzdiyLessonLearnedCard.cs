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
	/// 斩杀最后一个敌人后战斗进入结束阶段，此时 <see cref="CardCmd"/> 的升级命令会直接返回，
	/// 所以这种情况要自己走一遍它的步骤：记入本层历史、升级、播放升级动画。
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
