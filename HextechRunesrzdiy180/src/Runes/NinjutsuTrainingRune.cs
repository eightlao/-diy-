using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Saves;

namespace HextechRunesrzdiy180;

/// <summary>忍术修炼（猎人，黄金）：获得忍术卷轴。每场战斗每打出 7 张小刀得 1 点计数；到 3 随机获得苦无/手里剑，到 5 获得另一件。</summary>
public sealed class NinjutsuTrainingRune : HextechRelicBase
{
	private const int ShivsPerCount = 7;
	private const int FirstRewardCount = 3;
	private const int SecondRewardCount = 5;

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
		set => _firstGrant = Math.Clamp(value, 0, 2);
	}

	public override bool ShowCounter => true;

	public override int DisplayAmount => IsCanonical ? 0 : _count;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Shiv>()
	];

	public override bool IsAvailableForPlayer(Player player)
	{
		return IsSilentPlayer(player);
	}

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		if (Owner.GetRelic<NinjaScroll>() == null)
		{
			await ObtainRelic(ModelDb.Relic<NinjaScroll>().ToMutable());
		}
	}

	public override Task BeforeCombatStart()
	{
		SavedNinjutsuCountedThisCombat = 0;
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		SavedNinjutsuCountedThisCombat = 0;
		return Task.CompletedTask;
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (IsCountedShivPlay(cardPlay))
		{
			await ResolveShivProgress();
		}
	}

	public override async Task AfterCardPlayedLate(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (IsCountedShivPlay(cardPlay))
		{
			await ResolveShivProgress();
		}
	}

	private bool IsCountedShivPlay(CardPlay cardPlay)
	{
		return cardPlay.Card.Owner == Owner
			&& HextechKnifeHelper.IsShivLike(cardPlay.Card, Owner);
	}

	private async Task ResolveShivProgress()
	{
		if (Owner.Creature.IsDead || Owner.Creature.CombatState == null)
		{
			return;
		}

		int shivsPlayed = HextechCombatHistoryHelper.CountOwnedCardsPlayed(
			Owner,
			card => HextechKnifeHelper.IsShivLike(card, Owner));
		int earnedThisCombat = shivsPlayed / ShivsPerCount;
		if (earnedThisCombat <= _countedThisCombat)
		{
			return;
		}

		int gained = earnedThisCombat - _countedThisCombat;
		_countedThisCombat = earnedThisCombat;
		for (int i = 0; i < gained; i++)
		{
			int previous = _count;
			_count++;
			await ResolveThresholds(previous, _count);
		}

		InvokeDisplayAmountChanged();
	}

	private async Task ResolveThresholds(int previous, int current)
	{
		if (previous < FirstRewardCount && current >= FirstRewardCount)
		{
			await GrantFirstReward();
		}

		if (previous < SecondRewardCount && current >= SecondRewardCount)
		{
			await GrantSecondReward();
		}
	}

	private async Task GrantFirstReward()
	{
		bool hasKunai = Owner.GetRelic<Kunai>() != null;
		bool hasShuriken = Owner.GetRelic<Shuriken>() != null;
		if (hasKunai && hasShuriken)
		{
			return;
		}

		bool grantKunai;
		if (hasKunai)
		{
			grantKunai = false;
		}
		else if (hasShuriken)
		{
			grantKunai = true;
		}
		else
		{
			RunState runState = (RunState)Owner.RunState;
			grantKunai = HextechStableRandom.Index(
				runState,
				2,
				"ninjutsu-training",
				"first-reward",
				HextechStableRandom.PlayerKey(Owner)) == 0;
		}

		_firstGrant = grantKunai ? 1 : 2;
		if (grantKunai)
		{
			await ObtainRelic(ModelDb.Relic<Kunai>().ToMutable());
		}
		else
		{
			await ObtainRelic(ModelDb.Relic<Shuriken>().ToMutable());
		}
	}

	private async Task GrantSecondReward()
	{
		if (_firstGrant == 1)
		{
			if (Owner.GetRelic<Shuriken>() == null)
			{
				await ObtainRelic(ModelDb.Relic<Shuriken>().ToMutable());
			}

			return;
		}

		if (_firstGrant == 2)
		{
			if (Owner.GetRelic<Kunai>() == null)
			{
				await ObtainRelic(ModelDb.Relic<Kunai>().ToMutable());
			}
		}
	}

	private async Task ObtainRelic(RelicModel relic)
	{
		SaveManager.Instance.MarkRelicAsSeen(relic);
		Flash();
		await RelicCmd.Obtain(relic, Owner);
	}
}
