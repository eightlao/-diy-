namespace HextechRunesrzdiy220;

/// <summary>炸弹人在一次掉血后应执行的动作。</summary>
internal enum BombardierAction
{
	/// <summary>没有新增/积压的掉血档位。</summary>
	None,

	/// <summary>有积压档位，但场上有存活/死亡中的气态炸弹占位；保留到下一次掉血。</summary>
	Wait,

	/// <summary>有积压档位且场上是带幻像/同生共死的待复活气态炸弹：改为给它加一只炸弹的生命上限。</summary>
	BuffDyingBombs,

	/// <summary>有积压档位且场上没有气态炸弹：召唤一只。</summary>
	Summon
}

/// <summary>炸弹人掉血档位与行动选择的纯函数规则（便于离线覆盖 Hunter Killer 等边界）。</summary>
internal static class BombardierRules
{
	/// <summary>
	/// 已跨过的掉血档位数：每损失 <paramref name="amountPercent"/>% 最大生命算一档（25% → 25/50/75% 三档）。
	/// 用十进制逐档计算（如 121 血的 25% 是 30.25，损失 30 不触发、31 触发），并限制在存活范围内。
	/// </summary>
	internal static int CrossedMilestones(int maxHp, decimal currentHp, int amountPercent)
	{
		if (maxHp <= 0 || amountPercent <= 0)
		{
			return 0;
		}

		decimal hp = Math.Clamp(currentHp, 0m, maxHp);
		if (hp >= maxHp)
		{
			return 0;
		}

		decimal step = maxHp * amountPercent / 100m;
		if (step <= 0m)
		{
			return 0;
		}

		return (int)Math.Floor((maxHp - hp) / step);
	}

	/// <summary>
	/// 行动优先级：有积压档位时，先看存活炸弹（占位，保留档位），再看带复活能力的待复活炸弹（消耗一档加生命上限），
	/// 再看其它死亡中炸弹（占位，保留档位），最后才召唤。保证同一 25% 区间内不会连续补召，也不丢失已跨过的档位。
	/// </summary>
	internal static BombardierAction DecideAction(bool hasLiveGasBomb, bool hasDyingRevivingBomb, bool hasAnyDyingGasBomb, int pendingSummons)
	{
		if (pendingSummons <= 0)
		{
			return BombardierAction.None;
		}

		if (hasLiveGasBomb)
		{
			return BombardierAction.Wait;
		}

		if (hasDyingRevivingBomb)
		{
			return BombardierAction.BuffDyingBombs;
		}

		return hasAnyDyingGasBomb ? BombardierAction.Wait : BombardierAction.Summon;
	}
}

/// <summary>
/// 单个炸弹人能力的掉血档位进度（值类型，随 PowerModel 浅克隆按值复制，避免多个敌人共享同一份状态）。
/// 记录已结算到第几档与“已跨过但因炸弹占位尚未兑现”的待结算次数；读档后首次掉血用掉血前的血量初始化已结算档位，
/// 不会把读档前已经跨过的档位再召一次；治疗与最大生命变化只在下次掉血时按前后档位差推进，不追溯补召。
/// </summary>
internal struct BombardierThresholdState
{
	private int _amountPercent;
	private int _accounted;
	private int _pending;

	/// <summary>已跨过、但尚未实际兑现（召唤或加死亡炸弹上限）的次数。</summary>
	internal readonly int Pending => _pending;

	/// <summary>已经结算/记账的最高档位数（离线排查用）。</summary>
	internal readonly int AccountedMilestones => Math.Max(0, _accounted);

	/// <summary>
	/// 观测一次掉血：<paramref name="previousHp"/> 为掉血前生命，<paramref name="currentHp"/> 为掉血后生命。
	/// 返回本次新增的待结算次数；若最大生命/档位变化，则以掉血前的跨档数重新基准，避免因上限变化倒退补召。
	/// </summary>
	internal int Observe(int maxHp, decimal currentHp, decimal previousHp, int amountPercent)
	{
		if (maxHp <= 0 || amountPercent <= 0)
		{
			return 0;
		}

		int previousCrossed = BombardierRules.CrossedMilestones(maxHp, previousHp, amountPercent);
		int currentCrossed = BombardierRules.CrossedMilestones(maxHp, currentHp, amountPercent);
		if (_amountPercent != amountPercent)
		{
			_amountPercent = amountPercent;
			_accounted = previousCrossed;
		}

		// 治疗/最大生命变化可能让掉血前的理论档位高于已记账档位：只推进基准，不把“过去的变化”当成本次掉血补召。
		_accounted = Math.Max(_accounted, previousCrossed);
		int newlyReached = Math.Max(0, currentCrossed - _accounted);
		if (newlyReached > 0)
		{
			_accounted = currentCrossed;
			_pending += newlyReached;
		}

		return newlyReached;
	}

	/// <summary>实际兑现一次待结算档位；没有积压时返回 false。</summary>
	internal bool TryConsumePending()
	{
		if (_pending <= 0)
		{
			return false;
		}

		_pending--;
		return true;
	}

	/// <summary>兑现动作因异常失败时，把已扣掉的一次还回积压，留待下次掉血再试。</summary>
	internal void RefundPending()
	{
		_pending++;
	}
}
