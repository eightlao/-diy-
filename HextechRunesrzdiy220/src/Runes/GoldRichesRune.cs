namespace HextechRunesrzdiy220;

/// <summary>
/// 「金币灿灿」（通用）：你获得金币时，你额外获得等量的金币，其他存活玩家获得一半（向下取整，为 0 不发放）。
/// </summary>
public sealed class GoldRichesRune : PackHexRune
{
	// 额外发放的金币不再触发任何人的金币灿灿，避免多名玩家各持一份时相互递归。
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

		// 原本那份金币已入账。你额外拿等量；其他存活玩家拿一半，向下取整，为 0 就不发。
		Player owner = Owner;
		int ownBonus = gained;
		int teammateBonus = gained / 2;
		List<Player> teammates = owner.RunState.Players
			.Where(recipient => recipient != owner && recipient.Creature.IsAlive)
			.OrderBy(static recipient => recipient.NetId)
			.ToList();

		await Sharing.RunAsync(async () =>
		{
			Flash();
			try
			{
				await PlayerCmd.GainGold(ownBonus, owner);
			}
			catch (Exception ex)
			{
				PackLog.Warn("GoldRiches", $"own bonus failed: player={owner.NetId} amount={ownBonus} error={ex.GetType().Name}: {ex.Message}");
			}

			if (teammateBonus <= 0)
			{
				return;
			}

			foreach (Player teammate in teammates.Where(static teammate => teammate.Creature.IsAlive))
			{
				try
				{
					await PlayerCmd.GainGold(teammateBonus, teammate);
				}
				catch (Exception ex)
				{
					PackLog.Warn("GoldRiches", $"teammate share failed: owner={owner.NetId} target={teammate.NetId} amount={teammateBonus} error={ex.GetType().Name}: {ex.Message}");
				}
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
