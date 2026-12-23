namespace HextechRunesrzdiy180;

/// <summary>
/// 009「手摇鼓」：STS1 观者遗物 Damaru 的 1:1 移植。
/// 在你的回合开始时，获得 1 层真言。
/// （继承 HextechRelicBase 以被原版自然遗物池过滤排除；需 lead 把它加进 SharedRelicPool 才能让 RelicModel.Pool 可用。）
/// </summary>
public sealed class RzdiyDamaruRelic : HextechRelicBase
{
	private const string DamaruArtPath = "res://HextechRunesrzdiy180/images/relics/sts1_damaru_art.png";

	public override string PackedIconPath => DamaruArtPath;

	protected override string PackedIconOutlinePath => DamaruArtPath;

	protected override string BigIconPath => DamaruArtPath;

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner || Owner.Creature.IsDead || Owner.Creature.CombatState == null)
		{
			return;
		}

		Flash();
		await PowerCmd.Apply<RzdiyMantraPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, null);
	}
}
