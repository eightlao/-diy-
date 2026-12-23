namespace HextechRunesrzdiy180;

/// <summary>「最佳队友」（战士，联机）：每场战斗的第一个回合开始时打出肉盾；自己的回合结束时打出巨像并将其消耗。</summary>
public sealed class RzdiyHex002Rune : PackHexRune, IMultiplayerOnlyHex
{
	private bool _startedThisCombat;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Tank>(),
		HoverTipFactory.FromCard<Colossus>()
	];

	public override Task BeforeCombatStart()
	{
		_startedThisCombat = false;
		return Task.CompletedTask;
	}

	// 开场的牌放在首回合开始时打出：BeforeCombatStart 时牌堆和能量都还没准备好。
	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (_startedThisCombat || player != Owner || Owner.Creature.IsDead || Owner.Creature.CombatState == null)
		{
			return;
		}

		_startedThisCombat = true;
		Flash();
		await AutoPlay.PlayGeneratedAsync<Tank>(Owner, choiceContext);
	}

	public override async Task AfterTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side != Owner.Creature.Side || Owner.Creature.IsDead || Owner.Creature.CombatState == null)
		{
			return;
		}

		Flash();
		await AutoPlay.PlayGeneratedAsync<Colossus>(Owner, choiceContext, exhaust: true);
	}
}
