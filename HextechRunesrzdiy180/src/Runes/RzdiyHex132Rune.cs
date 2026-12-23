using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunesrzdiy180;

/// <summary>生成灵魂时，有55%使其变为灵魂+</summary>
public sealed partial class RzdiyHex132Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Soul>()
	];
	private const int UpgradeChancePercent = 55;
	private int _soulRolls;

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedRzdiy132SoulRolls
	{
		get => _soulRolls;
		set => _soulRolls = Math.Max(0, value);
	}

	protected override bool IsRoleAllowed(Player player) => IsNecrobinderPlayer(player);

	public override Task AfterCardGeneratedForCombat(CardModel card, Player? creator)
	{
		// 和 040 同一坑：AfterCardGeneratedForCombat 对敌方塞牌会以 creator=null 触发；只处理你自己生成的 Soul。
		if (creator != Owner
			|| card.Owner != Owner
			|| card is not Soul soul
			|| soul.IsUpgraded
			|| Owner.Creature.IsDead
			|| CombatManager.Instance.IsOverOrEnding)
		{
			return Task.CompletedTask;
		}

		int ordinal = _soulRolls;
		_soulRolls++;
		bool upgrade = HextechStableRandom.PercentChance(
			(RunState)Owner.RunState,
			UpgradeChancePercent,
			"rzdiy-132-soul",
			HextechStableRandom.PlayerKey(Owner),
			Owner.Creature.CombatState?.RoundNumber.ToString() ?? "0",
			ordinal.ToString());
		if (!upgrade)
		{
			return Task.CompletedTask;
		}

		Flash();
		CardCmd.Upgrade(soul, CardPreviewStyle.None);
		return Task.CompletedTask;
	}
}
