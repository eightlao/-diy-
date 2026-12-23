namespace HextechRunesrzdiy180;

/// <summary>战斗开始时，打出肉盾，回合结束时，打出巨像并将其消耗</summary>
public sealed partial class RzdiyHex002Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Tank>(),
		HoverTipFactory.FromCard<Colossus>()
	];
	private bool _startedThisCombat;

	protected override bool IsRoleAllowed(Player player) => IsNetworkMultiplayer() && IsIroncladPlayer(player);

	public override Task BeforeCombatStart()
	{
		_startedThisCombat = false;
		return Task.CompletedTask;
	}

	// 「战斗开始时自动打出」按本模组既定口径挂持有者首回合开始（此时牌堆/能量/出牌管线已就绪，
	// 也避免在 BeforeCombatStart 里打出被随后的能量重置覆盖）。每场战斗只触发一次。
	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (_startedThisCombat || player != Owner || Owner.Creature.IsDead || Owner.Creature.CombatState == null)
		{
			return;
		}

		_startedThisCombat = true;
		Flash();
		await RzdiyHexBatch001_023_Helper.CreateAndAutoPlay<Tank>(Owner, choiceContext);
	}

	public override async Task AfterTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side != Owner.Creature.Side || Owner.Creature.IsDead || Owner.Creature.CombatState == null)
		{
			return;
		}

		Flash();
		await RzdiyHexBatch001_023_Helper.CreateAndAutoPlay<Colossus>(Owner, choiceContext, exhaustAfterPlay: true);
	}
}
