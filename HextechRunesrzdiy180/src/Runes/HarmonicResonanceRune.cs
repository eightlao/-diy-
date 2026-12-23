namespace HextechRunesrzdiy180;

/// <summary>
/// 同协共振（通用，白银，仅联机）：你获得一张牌时，每名存活队友获得一张同样的牌。
/// 触发点取 AfterCardChangedPiles（牌从空牌堆进入 Deck）：卡牌奖励、事件/商店获得牌等都会经过 CardPileCmd.Add。
/// 联机奖励的选取在所有端都会执行同一段 CardPileCmd.Add，因此各端按同一规则复制即可，无需额外广播。
/// </summary>
public sealed class HarmonicResonanceRune : HextechRelicBase
{
	private static readonly HextechScopedDepthGuard ShareCardGuard = new();

	public override bool IsAvailableForPlayer(Player player)
	{
		return IsNetworkMultiplayer();
	}

	public override async Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel? clonedBy)
	{
		if (ShareCardGuard.IsActive
			|| oldPileType != PileType.None
			|| card.Pile?.Type != PileType.Deck
			|| card.Owner != Owner
			|| Owner.Creature.IsDead)
		{
			return;
		}

		IRunState runState = Owner.RunState;
		// 联机约定：别用 LocalContext 决定共享效果只在本地结算。奖励/获得路径在各端对称执行
		// AfterCardChangedPiles，因此所有端按同一 NetId 顺序各复制一份，不用 RewardSynchronizer
		// 广播（RewardSynchronizer 按 senderId 发回 sender 自己，无法指定“给队友”）。
		List<Player> teammates = runState.Players
			.Where(static player => player.Creature != null && !player.Creature.IsDead)
			.Where(player => player != Owner)
			.OrderBy(static player => player.NetId)
			.ToList();
		if (teammates.Count == 0)
		{
			return;
		}

		PackLog.Info("RzdiyHarmonic", $"share start: card={card.Id.Entry} source={Owner.NetId} targets={teammates.Count}.");
		await ShareCardGuard.RunAsync(async () =>
		{
			Flash();
			foreach (Player teammate in teammates)
			{
				if (teammate.Creature == null || teammate.Creature.IsDead)
				{
					continue;
				}

				try
				{
					CardModel copy = runState.CloneCard(card);
					// clonedBy=this 让其它“收到牌”类效果把它们自己排除（原版 BingBong 的 clonedBy==null 语义），
					// 同时本符文的 ShareCardGuard 会拦住复制体再次触发我们自己的 AfterCardChangedPiles。
					await CardPileCmd.GiveToAnotherPlayer(copy, teammate, PileType.Deck, CardPilePosition.Bottom, clonedBy: this);
				}
				catch (Exception ex)
				{
					// 一个队友的 Clone/Add 失败不能中断其余队友；记日志便于定位单端 UI/状态异常。
					PackLog.Warn("RzdiyHarmonic", $"share copy failed: card={card.Id.Entry} source={Owner.NetId} target={teammate.NetId} error={ex.GetType().Name}: {ex.Message}");
				}
			}
		});
	}
}
