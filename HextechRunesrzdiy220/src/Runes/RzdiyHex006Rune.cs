namespace HextechRunesrzdiy220;

/// <summary>「最佳队友」（亡灵契约师，联机）：每场战斗的第一个回合开始时，打出一张骸骨军团和一张彼岸一瞥+；生命值低于一半时再打出一张骸骨军团+。</summary>
public sealed class RzdiyHex006Rune : PackHexRune, IMultiplayerOnlyHex
{
	private bool _startedThisCombat;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<LegionOfBone>(),
		HoverTipFactory.FromCard<LegionOfBone>(upgrade: true),
		HoverTipFactory.FromCard<GlimpseBeyond>(upgrade: true)
	];

	public override Task BeforeCombatStart()
	{
		_startedThisCombat = false;
		return Task.CompletedTask;
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (_startedThisCombat || player != Owner || Owner.Creature.IsDead || Owner.Creature.CombatState == null)
		{
			return;
		}

		_startedThisCombat = true;
		Flash();
		await AutoPlay.PlayGeneratedAsync<LegionOfBone>(Owner, choiceContext);
		await AutoPlay.PlayGeneratedAsync<GlimpseBeyond>(Owner, choiceContext, upgraded: true);
		if (Owner.Creature.CurrentHp * 2 < Owner.Creature.MaxHp)
		{
			await AutoPlay.PlayGeneratedAsync<LegionOfBone>(Owner, choiceContext, upgraded: true);
		}
	}
}
