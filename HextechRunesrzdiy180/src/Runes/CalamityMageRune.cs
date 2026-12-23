namespace HextechRunesrzdiy180;

/// <summary>「天灾法师」（亡灵契约师）：敌人失去生命时，所有存活玩家（包括你）获得等量召唤；你的回合结束时，奥斯提失去其最大生命 70% 的生命。</summary>
public sealed class CalamityMageRune : PackHexRune
{
	// 召唤引出的效果如果又让敌人失去生命，不再触发，避免循环。
	private static readonly HextechScopedDepthGuard Summoning = new();

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DynamicVar("OstyHpLossPercent", 70m)
	];

	public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
	{
		if (Summoning.IsActive
			|| delta >= 0m
			|| creature.Side != CombatSide.Enemy
			|| Owner.Creature.IsDead
			|| Owner.Creature.CombatState is not { } combatState)
		{
			return;
		}

		List<Player> players = combatState.Players
			.Where(static player => player.Creature.IsAlive)
			.OrderBy(static player => player.NetId)
			.ToList();
		await Summoning.RunAsync(async () =>
		{
			Flash();
			BlockingPlayerChoiceContext choiceContext = new();
			foreach (Player player in players.Where(static player => player.Creature is { IsAlive: true, CombatState: not null }))
			{
				await OstyCmd.Summon(choiceContext, player, -delta, this);
			}
		});
	}

	public override async Task BeforeTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side != Owner.Creature.Side || Owner.Creature.IsDead || Owner.Osty is not { IsAlive: true } osty)
		{
			return;
		}

		decimal hpLoss = Math.Max(1m, Math.Floor(osty.MaxHp * DynamicVars["OstyHpLossPercent"].BaseValue / 100m));
		Flash([osty]);
		await CreatureCmd.Damage(choiceContext, osty, hpLoss, ValueProp.Unblockable | ValueProp.Unpowered, null, null);
	}
}
