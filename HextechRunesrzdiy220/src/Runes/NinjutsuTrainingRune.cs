using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Saves;

namespace HextechRunesrzdiy220;

/// <summary>「忍术修炼」（猎人）：拾起时获得忍术卷轴。每场战斗中每打出 7 张小刀计 1 点；计到 3 点时随机获得苦无或手里剑，计到 5 点时获得另一件。</summary>
public sealed class NinjutsuTrainingRune : PackHexRune
{
	private const int ShivsPerCount = 7;
	private const int FirstRewardCount = 3;
	private const int SecondRewardCount = 5;

	// 随存档保存的首件奖励。
	private const int FirstGrantKunai = 1;
	private const int FirstGrantShuriken = 2;

	private int _count;
	private int _countedThisCombat;
	private int _firstGrant;

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedNinjutsuCount
	{
		get => _count;
		set
		{
			_count = Math.Max(0, value);
			InvokeDisplayAmountChanged();
		}
	}

	/// <summary>本场战斗的小刀已经计了几点。不足 7 张的部分不带到下一场。</summary>
	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedNinjutsuCountedThisCombat
	{
		get => _countedThisCombat;
		set => _countedThisCombat = Math.Max(0, value);
	}

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedNinjutsuFirstGrant
	{
		get => _firstGrant;
		set => _firstGrant = Math.Clamp(value, 0, FirstGrantShuriken);
	}

	public override bool HasUponPickupEffect => true;

	public override bool ShowCounter => true;

	public override int DisplayAmount => IsCanonical ? 0 : _count;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Shiv>()
	];

	public override async Task AfterObtained()
	{
		await ObtainIfMissing<NinjaScroll>();
	}

	public override Task BeforeCombatStart()
	{
		_countedThisCombat = 0;
		return Task.CompletedTask;
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Card.Owner != Owner || !cardPlay.Card.Tags.Contains(CardTag.Shiv) || Owner.Creature.IsDead)
		{
			return;
		}

		int earned = CardHistory.CountShivsPlayed(Owner) / ShivsPerCount;
		while (_countedThisCombat < earned)
		{
			_countedThisCombat++;
			SavedNinjutsuCount++;
			if (_count == FirstRewardCount)
			{
				await GrantFirstReward();
			}
			else if (_count == SecondRewardCount)
			{
				await GrantSecondReward();
			}
		}
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_countedThisCombat = 0;
		return Task.CompletedTask;
	}

	private async Task GrantFirstReward()
	{
		bool hasKunai = Owner.GetRelic<Kunai>() != null;
		bool hasShuriken = Owner.GetRelic<Shuriken>() != null;
		if (hasKunai && hasShuriken)
		{
			return;
		}

		// 已有其中一件时直接给另一件。
		bool grantKunai = hasKunai == hasShuriken
			? HextechStableRandom.Index((RunState)Owner.RunState, 2, "ninjutsu-training", "first-reward", HextechStableRandom.PlayerKey(Owner)) == 0
			: hasShuriken;
		_firstGrant = grantKunai ? FirstGrantKunai : FirstGrantShuriken;
		await (grantKunai ? ObtainIfMissing<Kunai>() : ObtainIfMissing<Shuriken>());
	}

	private async Task GrantSecondReward()
	{
		switch (_firstGrant)
		{
			case FirstGrantKunai:
				await ObtainIfMissing<Shuriken>();
				break;
			case FirstGrantShuriken:
				await ObtainIfMissing<Kunai>();
				break;
		}
	}

	private async Task ObtainIfMissing<TRelic>() where TRelic : RelicModel
	{
		if (Owner.GetRelic<TRelic>() != null)
		{
			return;
		}

		RelicModel relic = ModelDb.Relic<TRelic>().ToMutable();
		SaveManager.Instance.MarkRelicAsSeen(relic);
		Flash();
		await RelicCmd.Obtain(relic, Owner);
	}
}
