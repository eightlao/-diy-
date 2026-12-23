namespace HextechRunesrzdiy180;

/// <summary>
/// 金币灿灿（通用，黄金）：你获得金币时，所有存活玩家（含你自己）额外获得等量金币。
/// AfterGoldGained 不携带本次金额，故在 ModifyGoldGained（入账前）记下余额，AfterGoldGained 时用差额还原实际到手量；
/// 对全体存活玩家的发放（包括自己）经过 PlayerCmd.GainGold，统一受各自的金币修正影响。共享守卫阻断
/// 这次额外发放再次触发金币灿灿（也阻断队友同样持有本符文时的来回触发）。
/// </summary>
public sealed class GoldRichesRune : HextechRelicBase
{
	private static readonly HextechScopedDepthGuard ShareGoldGuard = new();

	// ModifyGoldGained 在 player.Gold 入账前调用；记下入账前余额，AfterGoldGained 时用差额算本次实际获得的金币。
	private int _goldBeforeGain = -1;

	public override decimal ModifyGoldGained(Player player, decimal amount)
	{
		if (player == Owner && !ShareGoldGuard.IsActive)
		{
			_goldBeforeGain = player.Gold;
		}

		return amount;
	}

	public override async Task AfterGoldGained(Player player)
	{
		if (player != Owner)
		{
			return;
		}

		int goldBeforeGain = _goldBeforeGain;
		_goldBeforeGain = -1;
		if (ShareGoldGuard.IsActive || Owner.Creature.IsDead || goldBeforeGain < 0)
		{
			return;
		}

		int gained = player.Gold - goldBeforeGain;
		if (gained <= 0)
		{
			return;
		}

		// 2026-12-23 round152：按原始设计（notes：“所有玩家（含你）额外获得等量金币”）把 Owner 也列入收款人。
		// 旧实现 .Where(other => other != Owner) 导致单人就完全无效果、事件/升级我的小钱钱等金币来源都被误认为不触发。
		List<Player> recipients = Owner.RunState.Players
			.Where(static other => other.Creature != null && !other.Creature.IsDead)
			.OrderBy(static other => other.NetId)
			.ToList();
		if (recipients.Count == 0)
		{
			return;
		}

		await ShareGoldGuard.RunAsync(async () =>
		{
			Flash();
			foreach (Player recipient in recipients)
			{
				if (recipient.Creature == null || recipient.Creature.IsDead)
				{
					continue;
				}

				try
				{
					await PlayerCmd.GainGold(gained, recipient);
				}
				catch (Exception ex)
				{
					PackLog.Warn("RzdiyGoldRiches", $"gold share failed: source={Owner.NetId} target={recipient.NetId} amount={gained} error={ex.GetType().Name}: {ex.Message}");
				}
			}
		});
	}
	// round152：GainGold 的模型 hook（ModifyGoldGained）在个别调用上下文/其它模组替换监听枚举时可能缺席。
	// 用 Harmony prefix 在入账前直接记一次余额作为兜底；ModifyGoldGained 正常执行时仍会写入同一个值，不改变现有语义。
	[HarmonyPatch(typeof(PlayerCmd), nameof(PlayerCmd.GainGold), typeof(decimal), typeof(Player), typeof(bool))]
	[PackPatch("rune.gold-riches.gain-gold", "金币灿灿", Hexes = [typeof(GoldRichesRune)])]
	private static class GoldGainBalancePrefixPatch
	{
		[HarmonyPrefix]
		private static void Prefix(Player player)
		{
			if (ShareGoldGuard.IsActive)
			{
				return;
			}

			GoldRichesRune? rune = player.GetRelic<GoldRichesRune>();
			if (rune != null)
			{
				rune._goldBeforeGain = player.Gold;
			}
		}
	}
}
