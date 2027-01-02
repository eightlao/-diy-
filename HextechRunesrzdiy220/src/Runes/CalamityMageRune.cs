using MegaCrit.Sts2.Core.Models.Monsters;

namespace HextechRunesrzdiy220;

/// <summary>
/// 「天灾法师」（亡灵契约师）：敌人失去生命时，所有存活玩家（包括你）获得等量召唤。
/// 持有者的奥斯提通过本海克斯获得的召唤生命进入独立血量池；你的回合结束时，血量池变为 floor(池×20%)，
/// 并把血量池减少的值从持有者的奥斯提当前生命中扣除。
/// </summary>
public sealed class CalamityMageRune : PackHexRune
{
	internal const decimal OstyHpLossPercent = 80m;
	private const string LogTag = "CalamityMage";

	// 召唤引出的效果如果又让敌人失去生命，不再触发，避免循环。
	private static readonly HextechScopedDepthGuard Summoning = new();

	// 仅统计持有者自己的奥斯提通过本海克斯实际获得的整数召唤生命；
	// 每回合结束保留 20%（向下取整），余量跨回合保留，直到耗尽、奥斯提/持有者死亡或战斗重置。
	private decimal _summonHpPool;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DynamicVar("OstyHpLossPercent", OstyHpLossPercent)
	];

	/// <summary>实际进入血量池的召唤值：与 Osty 增加 MaxHp/Heal 的整数截断一致，非正值不入池。</summary>
	internal static decimal PoolGainFromSummon(decimal summoned)
	{
		return summoned > 0m ? Math.Floor(summoned) : 0m;
	}

	/// <summary>回合结束结算：血量池保留 floor(池×(100−损失百分比)/100)，损失=原池−保留。</summary>
	internal static (decimal Retained, decimal Loss) SettleTurnEndPool(decimal pool, decimal lossPercent)
	{
		if (pool <= 0m)
		{
			return (0m, 0m);
		}

		decimal clampedLoss = Math.Clamp(lossPercent, 0m, 100m);
		decimal retained = Math.Floor(pool * (100m - clampedLoss) / 100m);
		return (retained, pool - retained);
	}

	public override Task BeforeCombatStart()
	{
		ResetPool("combat start");
		return Task.CompletedTask;
	}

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
				SummonResult summon = await OstyCmd.Summon(choiceContext, player, -delta, this);
				if (player == Owner && summon.Creature != null)
				{
					_summonHpPool += PoolGainFromSummon(summon.Amount);
				}
			}
		});
	}

	public override async Task BeforeTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side != Owner.Creature.Side || Owner.Creature.IsDead)
		{
			if (Owner.Creature.IsDead)
			{
				ResetPool("owner dead at turn end");
			}
			return;
		}

		if (_summonHpPool <= 0m)
		{
			return;
		}

		if (Owner.Osty is not { IsAlive: true } osty)
		{
			ResetPool("Osty not alive at turn end");
			return;
		}

		decimal previousPool = _summonHpPool;
		(decimal retained, decimal hpLoss) = SettleTurnEndPool(previousPool, DynamicVars["OstyHpLossPercent"].BaseValue);
		_summonHpPool = retained;
		int previousHp = osty.CurrentHp;
		Flash([osty]);
		if (hpLoss > 0m)
		{
			await CreatureCmd.Damage(choiceContext, osty, hpLoss, ValueProp.Unblockable | ValueProp.Unpowered, null, null);
		}

		PackLog.Info(LogTag, $"Turn-end settlement: pool {previousPool} -> {_summonHpPool} (retained {retained}, loss {hpLoss}); Osty HP {previousHp} -> {osty.CurrentHp}/{osty.MaxHp}.");
	}

	public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature target, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
	{
		if (!wasRemovalPrevented
			&& (target == Owner.Creature || (target.PetOwner == Owner && target.Monster is Osty)))
		{
			ResetPool(target == Owner.Creature ? "owner died" : "Osty died");
		}

		return Task.CompletedTask;
	}

	private void ResetPool(string reason)
	{
		if (_summonHpPool <= 0m)
		{
			_summonHpPool = 0m;
			return;
		}

		decimal previousPool = _summonHpPool;
		_summonHpPool = 0m;
		PackLog.Info(LogTag, $"Summon HP pool reset ({reason}): {previousPool} -> 0.");
	}
}
