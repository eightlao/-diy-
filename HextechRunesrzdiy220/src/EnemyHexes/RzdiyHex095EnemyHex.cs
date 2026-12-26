namespace HextechRunesrzdiy220;

/// <summary>敌方「安东尼的怨恨」：玩家每移除牌组中的一张牌，失去 4/8/12 点生命。</summary>
/// <remarks>
/// round187 兼容性：原先挂在 Hook.BeforeCardRemoved 的尾随结算会在「固态时间」AfterCardPlayed 里
/// RemoveFromDeck 的途中提前扣血——此时牌还没真正离开牌组，并且还处在 AfterCardPlayed 的 Hook 迭代里；
/// 扣血可能致死/触发别的档事件、甚至让这次移除半途而废。现在改为挂在 CardPileCmd.RemoveFromDeck 的
/// 完成后：等本次移除（含 BeforeCardRemoved 里 096 的选牌等）全部结束了，再按“这次实际移除的牌数”
/// 结算 4/8/12 点生命。数值、频次与触发条件均不变（仅调整结算时机）；结算异常只写日志，不再回抛进移除流程。
/// </remarks>
public sealed class RzdiyHex095EnemyPower : EnemyHexPower
{
	[HarmonyPatch(typeof(CardPileCmd), nameof(CardPileCmd.RemoveFromDeck), typeof(IReadOnlyList<CardModel>), typeof(bool))]
	[PackPatch("enemy-hex.rzdiy-095.removal-hp-loss", "敌方海克斯：安东尼的怨恨")]
	private static class RemovalHpLossPatch
	{
		[ThreadStatic] private static int _settleDepth;

		[HarmonyPostfix]
		private static void Postfix(IReadOnlyList<CardModel> cards, ref Task __result)
		{
			if (cards.Count == 0
				|| cards[0].Owner is not { } firstOwner
				|| !EnemyHexState.IsActive<RzdiyHex096Rune>(firstOwner.RunState))
			{
				return;
			}

			// 移除完成后 card.Owner 可能已经清空：在 await 之前按玩家记下这次要结算的张数。
			List<(Player Player, int Count)> perPlayer = cards
				.Where(static card => card.Owner != null)
				.GroupBy(static card => card.Owner)
				.Select(static group => (group.Key!, group.Count()))
				.ToList();
			if (perPlayer.Count == 0)
			{
				return;
			}

			__result = SettleAfterAsync(__result, perPlayer);
		}

		private static async Task SettleAfterAsync(Task original, List<(Player Player, int Count)> perPlayer)
		{
			await original;
			if (_settleDepth > 4)
			{
				return;
			}

			_settleDepth++;
			try
			{
				foreach ((Player player, int count) in perPlayer)
				{
					Creature creature = player.Creature;
					if (creature.IsDead || !EnemyHexState.IsActive<RzdiyHex096Rune>(player.RunState))
					{
						continue;
					}

					int loss = EnemyHexRules.TierValue(player.RunState, 4, 8, 12) * count;
					if (loss <= 0)
					{
						continue;
					}

					await CreatureCmd.SetCurrentHp(creature, Math.Max(0, creature.CurrentHp - loss));
				}
			}
			catch (Exception ex)
			{
				PackLog.Warn("RzdiyHex095", $"removal HP loss settlement failed: {ex.GetType().Name}: {ex.Message}");
			}
			finally
			{
				_settleDepth--;
			}
		}
	}
}
