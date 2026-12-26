using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Localization;

namespace HextechRunesrzdiy220;

/// <summary>「瓶装旋风与火焰与闪电」（通用）：拾起时，从牌组中选择攻击牌、技能牌、能力牌各一张，使其获得固有。</summary>
public sealed class BottledStormRune : PackHexRune
{
	// 本体把持久固有写成卡牌存档里的同名属性，名字必须出现在某个模型的 [SavedProperty] 里才有联机编号，
	// 否则联机校验存档时报错。本包单独安装时只有这里登记，所以值恒为 0 也不能删，名字和类型不能改。
	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	private int SavedCosplayInnateMarker
	{
		get => 0;
		set { }
	}

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		await ChooseInnateCard(CardType.Attack, "bottledStormRune.attackPrompt");
		await ChooseInnateCard(CardType.Skill, "bottledStormRune.skillPrompt");
		await ChooseInnateCard(CardType.Power, "bottledStormRune.powerPrompt");
	}

	// 战斗中临时生成的牌没有对应的牌组原版（DeckVersion 为 null），不需要恢复。
	public override Task AfterCardEnteredCombat(CardModel card)
	{
		if (card.Owner != Owner
			|| card.DeckVersion is not { } deckVersion
			|| card.Keywords.Contains(CardKeyword.Innate))
		{
			return Task.CompletedTask;
		}

		if (HextechRunesApi.IsPersistentInnateTracked(deckVersion))
		{
			HextechRunesApi.RestorePersistentInnate(card);
		}
		else if (deckVersion.Keywords.Contains(CardKeyword.Innate))
		{
			card.AddKeyword(CardKeyword.Innate);
		}

		return Task.CompletedTask;
	}

	private async Task ChooseInnateCard(CardType type, string promptKey)
	{
		IEnumerable<CardModel> picked = await CardSelectCmd.FromDeckGeneric(
			Owner,
			new CardSelectorPrefs(new LocString("cards", promptKey), 1),
			card => card.Type == type && !card.Keywords.Contains(CardKeyword.Innate));
		foreach (CardModel card in picked)
		{
			// 原版存档不保存后加的关键词，登记后读档和重连才能恢复固有。
			HextechRunesApi.TrackPersistentInnate(card);
			CardCmd.ApplyKeyword(card, CardKeyword.Innate);
			Flash();
		}
	}
}
