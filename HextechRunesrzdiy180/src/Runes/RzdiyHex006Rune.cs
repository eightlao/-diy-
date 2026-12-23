namespace HextechRunesrzdiy180;

/// <summary>战斗开始时，打出一张骸骨军团，一张彼岸一瞥+，若自身生命值小于一半，则再打出一张骸骨军团+</summary>
/// 2026-12-22 round128：低于半血追加的 LegionOfBone 改为升级版（+），并补 LegionOfBone+ hover。
public sealed partial class RzdiyHex006Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<LegionOfBone>(),
		HoverTipFactory.FromCard<LegionOfBone>(upgrade: true),
		HoverTipFactory.FromCard<GlimpseBeyond>(upgrade: true)
	];
	private bool _startedThisCombat;

	protected override bool IsRoleAllowed(Player player) => IsNetworkMultiplayer() && IsNecrobinderPlayer(player);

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
		await RzdiyHexBatch001_023_Helper.CreateAndAutoPlay<LegionOfBone>(Owner, choiceContext);
		await RzdiyHexBatch001_023_Helper.CreateAndAutoPlay<GlimpseBeyond>(Owner, choiceContext, upgraded: true);
		if (Owner.Creature.CurrentHp * 2 < Owner.Creature.MaxHp)
		{
			// round128：生命低于一半的追加张为 骸骨军团+（升级版）。
			await RzdiyHexBatch001_023_Helper.CreateAndAutoPlay<LegionOfBone>(Owner, choiceContext, upgraded: true);
		}
	}
}
