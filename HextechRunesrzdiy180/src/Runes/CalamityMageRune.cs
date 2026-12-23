namespace HextechRunesrzdiy180;

/// <summary>
/// 天灾法师（亡灵契约师，棱彩）：每当敌人失去生命时，己方全体队友获得等数值的「召唤」；
/// 你的回合结束时，奥斯提失去其当前最大生命值 70% 的生命。
/// </summary>
public sealed class CalamityMageRune : HextechRelicBase
{
	// AsyncLocal 重入闸：只在当前异步执行流（包括它 await 出来的召唤链）内看到激活，不会压制并发事件的合法触发。
	private static readonly HextechScopedDepthGuard SummonGuard = new();

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DynamicVar("OstyHpLossPercent", 70m)
	];

	public override bool IsAvailableForPlayer(Player player) => IsNecrobinderPlayer(player);

	public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
	{
		if (SummonGuard.IsActive
			|| delta >= 0m
			|| Owner.Creature.IsDead
			|| creature.Side != CombatSide.Enemy
			|| Owner.Creature.CombatState is not HextechCombatState combatState)
		{
			return;
		}

		decimal amount = -delta;
		if (amount <= 0m)
		{
			return;
		}

		List<Player> teammates = combatState.Players
			.Where(static player => player.Creature != null && !player.Creature.IsDead)
			.OrderBy(static player => player.NetId)
			.ToList();
		if (teammates.Count == 0)
		{
			return;
		}

		// OstyCmd.Summon 会经 CreatureCmd.GainMaxHp/Heal 再触发 AfterCurrentHpChanged（受方是己方，不是敌人）；
		// 仍加一层重入闸，确保召唤链里不会再乘上一次。
		await SummonGuard.RunAsync(async () =>
		{
			Flash();
			BlockingPlayerChoiceContext choiceContext = new();
			foreach (Player teammate in teammates)
			{
				try
				{
					await OstyCmd.Summon(choiceContext, teammate, amount, this);
				}
				catch (Exception ex)
				{
					PackLog.Warn("RzdiyCalamityMage", $"ally summon failed: source={Owner.NetId} target={teammate.NetId} amount={amount} error={ex.GetType().Name}: {ex.Message}");
				}
			}
		});
	}

	public override async Task BeforeTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side != Owner.Creature.Side
			|| Owner.Creature.IsDead
			|| Owner.Osty is not { IsAlive: true } osty)
		{
			return;
		}

		decimal hpLoss = Math.Max(1m, Math.Floor((decimal)osty.MaxHp * DynamicVars["OstyHpLossPercent"].BaseValue / 100m));
		Flash([osty]);
		// 失去生命（不可格挡、不受增伤）：Osty 属己方，不会回灌到上面的“敌人失去生命”分支。
		await CreatureCmd.Damage(choiceContext, osty, hpLoss, ValueProp.Unblockable | ValueProp.Unpowered, null, null);
	}
}
