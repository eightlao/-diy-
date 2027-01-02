using MegaCrit.Sts2.Core.Models.Monsters;

namespace HextechRunesrzdiy220;

/// <summary>
/// 「天灾法师」（亡灵契约师）：敌人失去生命时，所有存活玩家（包括你）获得等量召唤。
/// 每位玩家用自己的奥斯提通过本海克斯实际获得的召唤生命建立独立血量池；玩家回合结束时，
/// 每位结束本回合的玩家的奥斯提使自己的池变为 floor(池×20%)，并从自己的当前生命中扣除池减少的值。
/// </summary>
public sealed class CalamityMageRune : PackHexRune
{
	internal const decimal OstyHpLossPercent = 80m;
	private const string LogTag = "CalamityMage";

	// 召唤引出的效果如果又让敌人失去生命，不再触发，避免循环。
	private static readonly HextechScopedDepthGuard Summoning = new();

	// 每位玩家独立血量池（key=玩家 NetId）：只统计该玩家自己的奥斯提通过本海克斯实际获得的整数召唤生命；
	// 每回合结束保留 20%（向下取整），余量跨回合保留，直到耗尽、本人/其奥斯提死亡或战斗重置。
	private readonly Dictionary<ulong, decimal> _summonHpPools = new();

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DynamicVar("OstyHpLossPercent", OstyHpLossPercent)
	];

	/// <summary>实际进入血量池的召唤值：与 Osty 增加 MaxHp/Heal 的整数截断一致，非正值不入池。</summary>
	internal static decimal PoolGainFromSummon(decimal summoned)
	{
		return summoned > 0m ? Math.Floor(summoned) : 0m;
	}

	/// <summary>把一次实际召唤结果累加到单个玩家的池中（不改变其他玩家的池）。</summary>
	internal static decimal PoolAfterSummon(decimal currentPool, decimal summoned)
	{
		return currentPool + PoolGainFromSummon(summoned);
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
		ResetAllPools("combat start");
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
				if (summon.Creature != null)
				{
					AddPoolGain(player, summon.Amount);
				}
			}
		});
	}

	public override async Task BeforeTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side != Owner.Creature.Side)
		{
			return;
		}

		if (Owner.Creature.IsDead)
		{
			ResetAllPools("owner dead at turn end");
			return;
		}

		if (Owner.Creature.CombatState is not { } combatState)
		{
			return;
		}

		// 与原版玩家侧回合结束一致：额外回合只结算正在结束该回合的玩家；正常回合结算全体玩家。
		IReadOnlyList<Player> extraTurnPlayers = CombatManager.Instance.PlayersTakingExtraTurn;
		IEnumerable<Player> endingPlayers = extraTurnPlayers.Count > 0 ? extraTurnPlayers : combatState.Players;
		foreach (Player player in endingPlayers.OrderBy(player => player == Owner ? 0 : 1).ThenBy(static player => player.NetId).ToList())
		{
			await SettlePlayerTurnEndAsync(choiceContext, player);
		}
	}

	public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature target, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
	{
		if (wasRemovalPrevented)
		{
			return Task.CompletedTask;
		}

		if (target == Owner.Creature)
		{
			ResetAllPools("owner died");
			return Task.CompletedTask;
		}

		if (target.Monster is Osty && target.PetOwner is { } petOwner)
		{
			ResetPlayerPool(petOwner, "Osty died");
			return Task.CompletedTask;
		}

		if (target.Player is { } deadPlayer)
		{
			ResetPlayerPool(deadPlayer, "player died");
		}

		return Task.CompletedTask;
	}

	private void AddPoolGain(Player player, decimal summoned)
	{
		decimal gain = PoolGainFromSummon(summoned);
		if (gain <= 0m)
		{
			return;
		}

		_summonHpPools.TryGetValue(player.NetId, out decimal currentPool);
		_summonHpPools[player.NetId] = PoolAfterSummon(currentPool, summoned);
	}

	private async Task SettlePlayerTurnEndAsync(PlayerChoiceContext choiceContext, Player player)
	{
		if (!_summonHpPools.TryGetValue(player.NetId, out decimal previousPool) || previousPool <= 0m)
		{
			_summonHpPools.Remove(player.NetId);
			return;
		}

		if (player.Creature.IsDead)
		{
			ResetPlayerPool(player, "player dead at turn end");
			return;
		}

		if (player.Osty is not { IsAlive: true } osty)
		{
			ResetPlayerPool(player, "Osty not alive at turn end");
			return;
		}

		(decimal retained, decimal hpLoss) = SettleTurnEndPool(previousPool, DynamicVars["OstyHpLossPercent"].BaseValue);
		if (retained <= 0m)
		{
			_summonHpPools.Remove(player.NetId);
		}
		else
		{
			_summonHpPools[player.NetId] = retained;
		}

		int previousHp = osty.CurrentHp;
		Flash([osty]);
		if (hpLoss > 0m)
		{
			await CreatureCmd.Damage(choiceContext, osty, hpLoss, ValueProp.Unblockable | ValueProp.Unpowered, null, null);
		}

		decimal remainingAfter = _summonHpPools.TryGetValue(player.NetId, out decimal remaining) ? remaining : 0m;
		PackLog.Info(LogTag, $"Turn-end settlement: player={player.NetId} pool {previousPool} -> {remainingAfter} (retained {retained}, loss {hpLoss}); Osty HP {previousHp} -> {osty.CurrentHp}/{osty.MaxHp}.");
	}

	private void ResetPlayerPool(Player player, string reason)
	{
		if (!_summonHpPools.TryGetValue(player.NetId, out decimal previousPool) || previousPool <= 0m)
		{
			_summonHpPools.Remove(player.NetId);
			return;
		}

		_summonHpPools.Remove(player.NetId);
		PackLog.Info(LogTag, $"Summon HP pool reset ({reason}): player={player.NetId} {previousPool} -> 0.");
	}

	private void ResetAllPools(string reason)
	{
		if (_summonHpPools.Count == 0)
		{
			return;
		}

		int count = _summonHpPools.Count;
		decimal total = 0m;
		foreach (decimal pool in _summonHpPools.Values)
		{
			total += pool;
		}
		_summonHpPools.Clear();
		PackLog.Info(LogTag, $"Summon HP pools reset ({reason}): {count} pool(s), total {total} -> 0.");
	}
}
