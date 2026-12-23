namespace HextechRunesrzdiy180;

/// <summary>「手摇鼓」：你的回合开始时获得 1 层真言。移植自《杀戮尖塔》观者的 Damaru。</summary>
/// <remarks>继承 <see cref="HextechRelicBase"/>，本体会把它排除在自然掉落之外。</remarks>
public sealed class RzdiyDamaruRelic : HextechRelicBase
{
	private const string DamaruIconPath = PackAssets.RelicImages + "sts1_damaru_art.png";

	public override string PackedIconPath => DamaruIconPath;

	protected override string PackedIconOutlinePath => DamaruIconPath;

	protected override string BigIconPath => DamaruIconPath;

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
