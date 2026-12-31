namespace HextechRunesrzdiy220;

/// <summary>炸弹人在一次掉血后应执行的动作。</summary>
internal enum BombardierAction
{
	/// <summary>没有可兑现的累计进度。</summary>
	None,

	/// <summary>进度已满，但场上有存活或死亡中的气态炸弹占位；正常路径下占位期间已暂停累计并丢弃多段欠账。</summary>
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
	/// 行动优先级：有可兑现进度时，先看存活炸弹（占位不召），再看带复活能力的待复活炸弹（消耗一段加生命上限），
	/// 再看其它死亡中炸弹（占位不召），最后才召唤。存活/普通死亡炸弹在场时调用方已暂停累计并丢弃多段欠账，
	/// 因此不会出现清掉炸弹后靠 1 点小伤害连续补召；待复活炸弹仍保留旧兼容的累计与加生命上限。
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
/// 进度按实际 HP 点数记账：存活气态炸弹在场时暂停累计；清掉后重新累计，掉血累加、净回血/实际缺口缩小回退；
/// 每满当前最大生命的 Amount% 兑现一段，兑现时只保留不足下一段的余量，多出的整段直接丢弃（不保留多段欠账）。
/// 因此清掉炸弹后必须重新累计满一段才会再召，不会出现“掉 1 血就补召”或“击杀炸弹后每次打击都补召”；
/// 仍可反复填满、反复触发，不是固定 25%/50%/75 档位只兑现一次。
/// 回血/上限缩小会按当前实际净缺口回退未兑现进度（含不足下一段的余量）；GainMaxHp 同时回血时（如 SoulEater）实际缺口不变，旧进度不变。
/// 待复活（幻像/同生共死）炸弹占位期间保留旧兼容：继续累计，满段改为给它加生命上限，不召新炸弹。
/// 读档/重连/重新施加后新实例从 0 开始，只统计之后的新掉血，不追溯旧血量或旧进度。
/// </summary>
internal struct BombardierChargeState
{
	// 尚未兑现的净掉血，单位是实际 HP 点数；始终 <= 当前实际缺口，且按整数 HP 累加，避免 decimal 分数累计误差。
	// 每次兑现后丢弃多出的整段，只保留不足下一段阈值的余量（正常应 < 阈值）。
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

	/// <summary>当前进度可兑现的次数（向下取整；不消费；正常兑现后最多只余不足一段）。</summary>
	internal readonly int ReadyTriggers(decimal maxHp, int amountPercent)
	{
		decimal threshold = ThresholdHp(maxHp, amountPercent);
		if (threshold <= 0m || _progressHp <= 0m)
		{
			return 0;
		}

		return (int)Math.Floor(_progressHp / threshold);
	}

	/// <summary>观测一次生命变化并累计实际掉血；等价于 <c>Observe(..., accumulateDamage: true)</c>（旧调用/测试兼容）。</summary>
	internal decimal Observe(decimal maxHp, decimal currentHp, decimal delta)
	{
		return Observe(maxHp, currentHp, delta, accumulateDamage: true);
	}

	/// <summary>
	/// 观测一次生命变化并返回实际当前生命变化（掉血为负、回血为正、仅上限变化为 0）。
	/// <paramref name="delta"/> 在掉血时是实际伤害，在回血时是治疗请求量（可能被上限截断）；
	/// 已有上次观测值时优先按上次当前生命计算实际变化；新实例首次为回血时保守地按 0 变化处理。
	/// <paramref name="accumulateDamage"/> 为 false 时，本次实际掉血只更新观测基线、不计入进度；回血与上限变化仍照常回退/夹紧。
	/// 存活气态炸弹（或普通死亡占位炸弹）在场时必须传 false：暂停下一段累计，避免炸弹在场期间的伤害变成后续 1 点伤害的欠账。
	/// </summary>
	internal decimal Observe(decimal maxHp, decimal currentHp, decimal delta, bool accumulateDamage)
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
			// 实际掉血：只有允许累计时才按实际损失点数累加；占位期间只更新基线，不形成欠账。
			if (accumulateDamage)
			{
				_progressHp += previousRaw - cur;
			}
		}
		else if (oldMissing > newMissing)
		{
			// 实际净回血或上限下降使缺口缩小：回退未兑现进度。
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

	/// <summary>兑现一段进度并丢弃多出的整段（只保留不足下一段的余量）；进度不足时返回 false。</summary>
	internal bool TryConsumeTrigger(decimal maxHp, int amountPercent)
	{
		decimal threshold = ThresholdHp(maxHp, amountPercent);
		if (threshold <= 0m || _progressHp < threshold)
		{
			return false;
		}

		// 不保留多段欠账：一次兑现只留下 modulo 阈值 的余量（如 160.75 在 80.25 阈值下只留 0.25）。
		// 这样一次大伤害/炸弹占位期间的大量伤害，不会变成清掉炸弹后连续几次 1 点伤害的补召。
		_progressHp %= threshold;
		return true;
	}

	/// <summary>占位期间丢弃进度里多出的整段，只保留不足下一段的余量；不改变不足一段的既有余量。</summary>
	internal void CapBelowThreshold(decimal maxHp, int amountPercent)
	{
		decimal threshold = ThresholdHp(maxHp, amountPercent);
		if (threshold > 0m && _progressHp >= threshold)
		{
			_progressHp %= threshold;
		}
	}

	/// <summary>兑现动作因异常失败时，把已扣掉的一段还回进度，留待后续掉血再试；兑现时已丢弃的多出整段不恢复，避免重新形成欠账。</summary>
	internal void RefundTrigger(decimal maxHp, int amountPercent)
	{
		decimal threshold = ThresholdHp(maxHp, amountPercent);
		if (threshold > 0m)
		{
			_progressHp += threshold;
		}
	}
}
