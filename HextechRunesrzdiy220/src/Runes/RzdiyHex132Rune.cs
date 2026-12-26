using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunesrzdiy220;

/// <summary>「重叠之灵」（亡灵契约师）：你生成的灵魂有 55% 的概率变为灵魂+。</summary>
public sealed class RzdiyHex132Rune : PackHexRune
{
	private const int UpgradeChancePercent = 55;

	private int _soulRolls;

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedRzdiy132SoulRolls
	{
		get => _soulRolls;
		set => _soulRolls = Math.Max(0, value);
	}

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Soul>()
	];

	public override Task AfterCardGeneratedForCombat(CardModel card, Player? creator)
	{
		if (creator != Owner
			|| card.Owner != Owner
			|| card is not Soul { IsUpgraded: false }
			|| Owner.Creature.IsDead
			|| CombatManager.Instance.IsOverOrEnding)
		{
			return Task.CompletedTask;
		}

		int ordinal = _soulRolls;
		_soulRolls++;
		if (HextechStableRandom.PercentChance(
			(RunState)Owner.RunState,
			UpgradeChancePercent,
			"rzdiy-132-soul",
			HextechStableRandom.PlayerKey(Owner),
			Owner.Creature.CombatState?.RoundNumber.ToString() ?? "0",
			ordinal.ToString()))
		{
			Flash();
			CardCmd.Upgrade(card, CardPreviewStyle.None);
		}

		return Task.CompletedTask;
	}
}
