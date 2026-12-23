namespace HextechRunesrzdiy180;

/// <summary>「金币灿灿」（通用）：你获得金币时，所有存活玩家（包括你）额外获得等量金币。</summary>
public sealed class GoldRichesRune : PackHexRune
{
	// 额外发放的金币不再触发任何人的金币灿灿。
	private static readonly HextechScopedDepthGuard Sharing = new();

	// 原版的 AfterGoldGained 不带金额，只能用入账前后的差额得到实际获得的数量。
	private int? _goldBeforeGain;

	public override async Task AfterGoldGained(Player player)
	{
		if (player != Owner || Sharing.IsActive || _goldBeforeGain is not { } goldBeforeGain)
		{
			return;
		}

		_goldBeforeGain = null;
		int gained = player.Gold - goldBeforeGain;
		if (gained <= 0 || Owner.Creature.IsDead)
		{
			return;
		}

		List<Player> recipients = Owner.RunState.Players
			.Where(static recipient => recipient.Creature.IsAlive)
			.OrderBy(static recipient => recipient.NetId)
			.ToList();
		await Sharing.RunAsync(async () =>
		{
			Flash();
			foreach (Player recipient in recipients.Where(static recipient => recipient.Creature.IsAlive))
			{
				await PlayerCmd.GainGold(gained, recipient);
			}
		});
	}

	/// <summary>记录入账前的金币。</summary>
	[HarmonyPatch(typeof(PlayerCmd), nameof(PlayerCmd.GainGold), typeof(decimal), typeof(Player), typeof(bool))]
	[PackPatch("rune.gold-riches.gain-gold", "金币灿灿", Hexes = [typeof(GoldRichesRune)])]
	private static class GainGoldPatch
	{
		[HarmonyPrefix]
		private static void Prefix(Player player)
		{
			if (!Sharing.IsActive && player.GetRelic<GoldRichesRune>() is { } rune)
			{
				rune._goldBeforeGain = player.Gold;
			}
		}
	}
}
