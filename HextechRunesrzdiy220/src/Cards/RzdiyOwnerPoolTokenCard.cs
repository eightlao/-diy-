using MegaCrit.Sts2.Core.Models.CardPools;

namespace HextechRunesrzdiy220;

/// <summary>
/// 本包 26 张新增牌的统一基类（085 除外，它要保持自己的卡池归属）：卡池归属、联机身份与 <see cref="HextechOwnerPoolTokenCard"/> 一致，
/// 但外观显示池固定为衍生卡池（Token），让全部新卡都画无色框架 <c>card_frame_colorless</c>，不再跟随持有者角色或稀有度变成职业/金色框架。
/// </summary>
/// <remarks>视觉池只影响 CardModel.FrameMaterial、EnergyIcon 与「无色牌」判定（传家宝锤等）；真正的卡池归属仍由 Pool 决定。
/// 26 张新卡均为 Token 稀有度（085 原先的 Rare 是沿用 Exhume 塔一稀有度造成的，现也改为 Token），横幅材质随之为普通（非 Rare 金色）。</remarks>
public abstract class RzdiyOwnerPoolTokenCard : CardModel
{
	protected RzdiyOwnerPoolTokenCard(
		int canonicalEnergyCost,
		CardType type,
		CardRarity rarity,
		TargetType targetType,
		bool shouldShowInCardLibrary)
		: base(canonicalEnergyCost, type, rarity, targetType, shouldShowInCardLibrary)
	{
	}

	/// <summary>与上游 <see cref="HextechOwnerPoolTokenCard"/> 完全相同的卡池归属，保持牌组/奖励/联机身份不变。</summary>
	public sealed override CardPoolModel Pool => IsMutable && Owner != null
		? Owner.Character.CardPool
		: ModelDb.CardPool<TokenCardPool>();

	/// <summary>所有新卡统一显示无色框架（<c>card_frame_colorless</c>）与无色能量图标。</summary>
	public sealed override CardPoolModel VisualCardPool => ModelDb.CardPool<TokenCardPool>();

	public abstract override string PortraitPath { get; }

	public sealed override IEnumerable<string> AllPortraitPaths => [PortraitPath];
}
