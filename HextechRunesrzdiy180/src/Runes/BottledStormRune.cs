using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Localization;

namespace HextechRunesrzdiy180;

/// <summary>瓶装旋风与火焰与闪电（通用，黄金）：获得时分别选择一张攻击/技能/能力牌，使其获得固有。</summary>
public sealed class BottledStormRune : HextechRelicBase
{
	public override bool HasUponPickupEffect => true;

	// round141：在卡牌 Props 里写 SavedCosplayInnateMarker（HextechRunesApi.PersistentInnateMarkerSavedPropertyName）。
	// 该名字的官方 [SavedProperty] 占位载体只在 SponsorPack.CosplayRune 里；180 独立包不带 SponsorPack 时
	// 该名不在 ModelIdSerializationCache 的 SavedProperty net-id 表 → 联机存档校验直接抛
	// "SavedProperty name SavedCosplayInnateMarker could not be mapped to any net ID!"。
	// 本属性就是 180 自己的占位登记载体（恒0、不存值）：名字与类型属于 net-id 布局契约，不能改。
	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	private int SavedCosplayInnateMarker
	{
		get => 0;
		set { }
	}


	public override async Task AfterObtained()
	{
		await InnateOne(CardType.Attack, "bottledStormRune.attackPrompt");
		await InnateOne(CardType.Skill, "bottledStormRune.skillPrompt");
		await InnateOne(CardType.Power, "bottledStormRune.powerPrompt");
	}

	private async Task InnateOne(CardType type, string promptKey)
	{
		IEnumerable<CardModel> picked = await CardSelectCmd.FromDeckGeneric(
			Owner,
			new CardSelectorPrefs(new LocString("cards", promptKey), 1),
			card => card.Type == type && !card.Keywords.Contains(CardKeyword.Innate));
		foreach (CardModel card in picked)
		{
			// round141：Innate 是「运行期附加关键词」，原版不序列化 Keywords；必须 TrackPersistentInnate 才会
			// 在 CardModel.ToSerializable 时写 SavedCosplayInnateMarker，读档/重连后 FromSerializable 才能恢复固有。
			HextechRunesApi.TrackPersistentInnate(card);
			CardCmd.ApplyKeyword(card, CardKeyword.Innate);
			Flash();
		}
	}

	public override Task AfterCardEnteredCombat(CardModel card)
	{
		// 2026-12-22 round119：战斗中生成的牌（大奖/JackpotUpgradeRune、幸运方块等）DeckVersion == null。
		// 旧代码直接 card.DeckVersion.Keywords → NullReferenceException，恰好卡在生成牌加入手牌的
		// AfterCardEnteredCombat 链里，造成「大奖」With 固有 + 升级：大奖 发动后停在半空（OnPlay 被中断）。
		// 生成牌没有牌组原版，本来就不需要恢复固有；必须显式判空。
		if (card.Owner == Owner
			&& card.DeckVersion is { } deckVersion
			&& (HextechRunesApi.IsPersistentInnateTracked(deckVersion) || deckVersion.Keywords.Contains(CardKeyword.Innate))
			&& !card.Keywords.Contains(CardKeyword.Innate))
		{
			if (HextechRunesApi.IsPersistentInnateTracked(deckVersion))
			{
				HextechRunesApi.RestorePersistentInnate(card);
			}
			else
			{
				card.AddKeyword(CardKeyword.Innate);
			}
		}

		return Task.CompletedTask;
	}
}
