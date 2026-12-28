namespace HextechRunesrzdiy220;

/// <summary>「勤学精进」（通用，仅单人）：拾起时获得一张勤学精进。</summary>
/// <remarks>
/// 战末斩杀时 <c>CardCmd.Upgrade</c> 在结束阶段会直接返回，所以卡片把待升级次数记在这里；
/// 奖励界面展示前（或没有奖励的战后结算）再按拾起磨刀石的水平预览形式升级。
/// 次数随存档保存：战末存档发生在奖励界面之前，读档回到未结束的奖励流程时仍能补上升级。
/// </remarks>
public sealed class RzdiyHex023Rune : PackHexRune
{
	private int _pendingUpgrades;

	/// <summary>尚未兑现的战末升级次数，由持有者自己的勤学精进在战斗结束阶段累计。</summary>
	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedPendingLessonUpgrades
	{
		get => _pendingUpgrades;
		set => _pendingUpgrades = Math.Max(0, value);
	}

	protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<RzdiyLessonLearnedCard>()];

	public override bool HasUponPickupEffect => true;

	protected override bool IsSelectable(Player player) => !IsNetworkMultiplayer();

	public override async Task AfterObtained()
	{
		Flash();
		await AddCardCopiesToDeckOrHand<RzdiyLessonLearnedCard>(1);
	}

	/// <summary>战末斩杀时记下一次待升级；同一场战斗可以累计多次。</summary>
	internal void QueuePendingUpgrade()
	{
		_pendingUpgrades++;
	}

	// 新战斗开始时清掉上一场未兑现的次数：正常战末一定由下面两个战后 Hook 之一消费，
	// 只有奖励流程异常中断时才会残留，不能带到下一场战斗的奖励界面。
	public override Task BeforeCombatStart()
	{
		_pendingUpgrades = 0;
		return Task.CompletedTask;
	}

	// 有奖励的战斗：奖励已生成、奖励界面即将展示，此时战斗已结束（IsEnding=false），
	// 使用 CardCmd.Upgrade 的默认水平预览，与战后拾起磨刀石相同。
	public override Task BeforeCombatRewardOffered(RewardsSet rewards, CombatRoom room)
	{
		if (rewards.Player == Owner)
		{
			ConsumePendingUpgrades();
		}

		return Task.CompletedTask;
	}

	// 不给奖励的战斗没有奖励界面，改在战斗胜利结算时消费，避免次数丢失或留到下一场。
	public override Task AfterCombatVictory(CombatRoom room)
	{
		if (!room.Encounter.ShouldGiveRewards)
		{
			ConsumePendingUpgrades();
		}

		return Task.CompletedTask;
	}

	private void ConsumePendingUpgrades()
	{
		int pending = _pendingUpgrades;
		if (pending <= 0)
		{
			return;
		}

		// 先清零：没有可升级的牌、牌不够，或奖励流程重复调用时都算已消费，不重复也不囤积。
		_pendingUpgrades = 0;

		RunState runState = (RunState)Owner.RunState;
		for (int i = 0; i < pending; i++)
		{
			List<CardModel> upgradable = Owner.Deck.Cards.Where(static card => card.IsUpgradable).ToList();
			if (upgradable.Count == 0)
			{
				break;
			}

			// 沿用原来的盐字符串；延迟到同一场战斗的奖励前依次挑选，每点待升级调用一次 CardCmd.Upgrade。
			int index = HextechStableRandom.Index(
				runState,
				upgradable.Count,
				"rzdiy-023-lesson-learned",
				HextechStableRandom.PlayerKey(Owner),
				i.ToString());
			CardCmd.Upgrade(upgradable[index]);
		}
	}
}
