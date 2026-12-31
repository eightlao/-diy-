namespace HextechRunesrzdiy220;

/// <summary>炸弹人在一次掉血后应执行的动作。</summary>
internal enum BombardierAction
{
	/// <summary>没有新增/积压的待结算次数。</summary>
	None,

	/// <summary>有积压次数，但场上有存活或死亡中的气态炸弹占位；保留到下一次掉血。</summary>
	Wait,

	/// <summary>有积压次数且场上是带幻像/同生共死的待复活气态炸弹：改为给它加一只炸弹的生命上限。</summary>
	BuffDyingBombs,

	/// <summary>有积压次数且场上没有气态炸弹：召唤一只。</summary>
	Summon
}

/// <summary>炸弹人掉血累计与行动选择的纯函数规则（便于离线覆盖 Hunter Killer、治疗、跨多段等边界）。</summary>
internal static class BombardierRules
{
	/// <summary>
	/// 行动优先级：有积压次数时，先看存活炸弹（占位，保留次数），再看带复活能力的待复活炸弹（消耗一次加生命上限），
	/// 再看其它死亡中炸弹（占位，保留次数），最后才召唤。保证同一段掉血内不会连续补召，也不丢失已累计的次数。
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
/// 单个炸弹人能力实例的累计掉血进度（值类型，随 PowerModel 克隆按值复制，避免多个敌人共享同一份状态）。
/// 每次掉血按当前最大生命的比例累加，每满 Amount% 记一次待结算并扣除该段，溢出保留到下一轮；
/// 因此触发后可以继续累计、反复填满，不是固定 25%/50%/75% 档位只兑现一次。
/// 治疗会回退尚未兑现的进度，但已记入待结算的次数不会被治疗抹掉；读档/重连/重新施加后从 0 开始，
/// 只统计之后的新掉血，不追溯旧血量或旧进度，避免重载后补召。
/// </summary>
internal struct BombardierChargeState
{
	// 尚未兑现的累计掉血，按当前最大生命的比例记账；始终小于当前 Amount%，避免固定档位化。
	private decimal _charge;

	// 已累计满 Amount%、但因为场上炸弹占位或单次掉血跨过多段尚未兑现的次数。
	private int _pending;

	/// <summary>尚未兑现的累计掉血（0~1 的比例，排查/测试用）。</summary>
	internal readonly decimal Charge => _charge;

	/// <summary>尚未兑现的累计掉血百分比（例如 5.00 表示已累计掉血 5%）。</summary>
	internal readonly decimal ChargePercent => _charge * 100m;

	/// <summary>已累计满阈值、但尚未实际兑现（召唤或加死亡炸弹上限）的次数。</summary>
	internal readonly int Pending => _pending;

	/// <summary>
	/// 观测一次生命变化（掉血或回血）。<paramref name="maxHp"/> 是变化后的最大生命；
	/// <paramref name="previousHp"/> 是变化前当前生命；<paramref name="currentHp"/> 是变化后当前生命。
	/// 返回本次新记入待结算的次数；回血只会减少未兑现进度，不会返回次数。
	/// </summary>
	internal int Observe(decimal maxHp, decimal previousHp, decimal currentHp, int amountPercent)
	{
		if (maxHp <= 0m || amountPercent <= 0)
		{
			return 0;
		}

		decimal threshold = amountPercent / 100m;
		decimal prev = Math.Clamp(previousHp, 0m, maxHp);
		decimal cur = Math.Clamp(currentHp, 0m, maxHp);
		decimal missingBefore = (maxHp - prev) / maxHp;
		decimal missingAfter = (maxHp - cur) / maxHp;

		// 最大生命变化可能让旧进度超过当前实际已损失生命；先夹到实际缺口，避免“血量没掉却凭旧进度再召”。
		if (_charge > missingBefore)
		{
			_charge = missingBefore;
		}

		if (cur > prev)
		{
			// 真实回血（含 SoulEater 等“加最大生命并回血”）：只回退尚未兑现的进度，已记待结算不丢。
			_charge = Math.Max(0m, _charge - (cur - prev) / maxHp);
			if (_charge > missingAfter)
			{
				_charge = missingAfter;
			}

			return 0;
		}

		if (cur < prev)
		{
			_charge += (prev - cur) / maxHp;
			int banked = 0;
			while (_charge >= threshold)
			{
				_charge -= threshold;
				_pending++;
				banked++;
			}

			if (_charge > missingAfter)
			{
				_charge = missingAfter;
			}

			return banked;
		}

		return 0;
	}

	/// <summary>实际兑现一次待结算次数；没有积压时返回 false。</summary>
	internal bool TryConsumePending()
	{
		if (_pending <= 0)
		{
			return false;
		}

		_pending--;
		return true;
	}

	/// <summary>兑现动作因异常失败时，把已扣掉的一次还回待结算，留待下次掉血再试。</summary>
	internal void RefundPending()
	{
		_pending++;
	}
}
