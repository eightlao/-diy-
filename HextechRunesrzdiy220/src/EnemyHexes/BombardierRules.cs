namespace HextechRunesrzdiy220;

/// <summary>炸弹人在一次掉血后应执行的动作。</summary>
internal enum BombardierAction
{
	/// <summary>没有可兑现的累计进度。</summary>
	None,

	/// <summary>进度已满，但场上有存活或死亡中的气态炸弹占位；保留到下一次掉血。</summary>
	Wait,

	/// <summary>进度已满且场上是带幻像/同生共死的待复活气态炸弹：改为给它加一只炸弹的生命上限。</summary>
	BuffDyingBombs,

	/// <summary>进度已满且场上没有气态炸弹：召唤一只。</summary>
	Summon
}

/// <summary>炸弹人净掉血累计与行动选择的纯函数规则（便于离线覆盖 Hunter Killer、治疗、跨多段等边界）。</summary>
internal static class BombardierRules
{
	/// <summary>
	/// 行动优先级：有可兑现进度时，先看存活炸弹（占位，保留多段进度），再看带复活能力的待复活炸弹（消耗一段加生命上限），
	/// 再看其它死亡中炸弹（占位，保留多段进度），最后才召唤。占位或一次掉血跨多段都不会暂停累计或丢弃溢出整段，
	/// 多段欠账留到后续掉血逐段兑现；是否入账（例如爪牙过滤）由调用方在观测前决定，本状态机只记账。
	/// </summary>
	internal static BombardierAction DecideAction(bool hasLiveGasBomb, bool hasDyingRevivingBomb, bool hasAnyDyingGasBomb, int readyTriggers)
	{
		if (readyTriggers <= 0)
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
/// 单个炸弹人能力实例的累计净掉血进度（值类型，随 PowerModel 克隆按值复制，避免多个敌人共享同一份状态）。
/// 进度按实际 HP 点数记账：掉血累加、净回血/实际缺口缩小回退；无论场上是否有炸弹占位，掉血都照常累计；
/// 每满当前最大生命的 Amount% 兑现一段并扣除，余量继续保留（一次大伤害跨多段可保留多段欠账，后续掉血逐段兑现），
/// 因此可以反复填满、反复触发，不是固定 25%/50%/75 档位只兑现一次，也不设每场硬上限。
/// 回血会连同已记满但尚未兑现的部分一起回退（严格按当前净缺口），不会留下“回血后 1 点伤害就补召”的欠账。
/// GainMaxHp 同时回血时（如 SoulEater）：当前生命与最大生命同增，实际缺口不变，旧进度不变；不会把这次回血重复扣减。
/// 读档/重连/重新施加后新实例从 0 开始，只统计之后的新掉血，不追溯旧血量或旧进度。
/// </summary>
internal struct BombardierChargeState
{
	// 尚未兑现的净掉血，单位是实际 HP 点数；始终 <= 当前实际缺口，且按整数 HP 累加，避免 decimal 分数累计误差。
	private decimal _progressHp;

	// 上一次观测到的当前/最大生命；0 表示尚未观测（新实例/读档/重连）。
	private decimal _lastHp;
	private decimal _lastMaxHp;

	/// <summary>尚未兑现的净掉血（实际 HP 点数，排查/测试用）。</summary>
	internal readonly decimal ProgressHp => _progressHp;

	/// <summary>当前未兑现进度占最大生命的百分比（排查/日志用）。</summary>
	internal readonly decimal ProgressPercent(decimal maxHp)
	{
		return maxHp <= 0m ? 0m : _progressHp * 100m / maxHp;
	}

	/// <summary>一段兑现所需的实际 HP 点数（当前最大生命 × Amount%）。</summary>
	internal static decimal ThresholdHp(decimal maxHp, int amountPercent)
	{
		return maxHp <= 0m || amountPercent <= 0 ? 0m : maxHp * amountPercent / 100m;
	}

	/// <summary>当前进度可兑现的次数（向下取整；不消费）。</summary>
	internal readonly int ReadyTriggers(decimal maxHp, int amountPercent)
	{
		decimal threshold = ThresholdHp(maxHp, amountPercent);
		if (threshold <= 0m || _progressHp <= 0m)
		{
			return 0;
		}

		return (int)Math.Floor(_progressHp / threshold);
	}

	/// <summary>
	/// 观测一次生命变化并返回实际当前生命变化（掉血为负、回血为正、仅上限变化为 0）。
	/// <paramref name="delta"/> 在掉血时是实际伤害，在回血时是治疗请求量（可能被上限截断）；
	/// 已有上次观测值时优先按上次当前生命计算实际变化；新实例首次为回血时保守地按 0 变化处理。
	/// </summary>
	internal decimal Observe(decimal maxHp, decimal currentHp, decimal delta)
	{
		if (maxHp <= 0m)
		{
			_progressHp = 0m;
			_lastHp = 0m;
			_lastMaxHp = 0m;
			return 0m;
		}

		decimal cur = Math.Clamp(currentHp, 0m, maxHp);
		decimal previousRaw;
		if (_lastHp > 0m)
		{
			previousRaw = _lastHp;
		}
		else if (delta < 0m)
		{
			// 掉血 hook 的 delta 是实际伤害；新实例首次观测到掉血时用它还原变化前生命。
			previousRaw = Math.Clamp(currentHp - delta, 0m, maxHp);
		}
		else
		{
			// 新实例首次就是回血（请求量可能大于实际回血）：不猜测旧血量，保守按无变化处理。
			previousRaw = cur;
		}

		decimal oldMax = _lastMaxHp > 0m ? _lastMaxHp : maxHp;
		decimal oldMissing = Math.Max(0m, oldMax - previousRaw);
		decimal newMissing = Math.Max(0m, maxHp - cur);

		if (cur < previousRaw)
		{
			// 实际掉血：按实际损失点数累加。
			_progressHp += previousRaw - cur;
		}
		else if (oldMissing > newMissing)
		{
			// 实际净回血或上限下降使缺口缩小：回退未兑现进度（包括已记满尚未兑现的部分）。
			// GainMaxHp+Heal 同增时 oldMissing == newMissing，不会把“上限增加带来的回血”重复扣减。
			_progressHp = Math.Max(0m, _progressHp - (oldMissing - newMissing));
		}

		if (_progressHp > newMissing)
		{
			_progressHp = newMissing;
		}

		_lastHp = cur;
		_lastMaxHp = maxHp;
		return cur - previousRaw;
	}

	/// <summary>兑现一段进度并保留其余整段欠账（多段可继续在后续掉血兑现）；进度不足时返回 false。</summary>
	internal bool TryConsumeTrigger(decimal maxHp, int amountPercent)
	{
		decimal threshold = ThresholdHp(maxHp, amountPercent);
		if (threshold <= 0m || _progressHp < threshold)
		{
			return false;
		}

		_progressHp -= threshold;
		if (_progressHp < 0m)
		{
			_progressHp = 0m;
		}

		return true;
	}

	/// <summary>兑现动作因异常失败时，把已扣掉的一段还回进度，留待后续掉血再试。</summary>
	internal void RefundTrigger(decimal maxHp, int amountPercent)
	{
		decimal threshold = ThresholdHp(maxHp, amountPercent);
		if (threshold > 0m)
		{
			_progressHp += threshold;
		}
	}
}
